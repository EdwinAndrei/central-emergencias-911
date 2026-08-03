using CentralEmergencias.Api.Data;
using CentralEmergencias.Api.Dtos;
using CentralEmergencias.Shared.Enums;
using CentralEmergencias.Shared.Models;
using MongoDB.Driver;

namespace CentralEmergencias.Api.Services;

public sealed class BalanceService : IBalanceService
{
    private readonly MongoReadContext _mongoContext;
    private readonly ILogger<BalanceService> _logger;

    public BalanceService(
        MongoReadContext mongoContext,
        ILogger<BalanceService> logger)
    {
        _mongoContext = mongoContext;
        _logger = logger;
    }

    public async Task<IReadOnlyList<BalanceDistritoResponse>>
        ObtenerTodosAsync(
            CancellationToken cancellationToken = default)
    {
        var distritos = await _mongoContext.Distritos
            .Find(
                FilterDefinition<DistritoOperativo>.Empty)
            .SortBy(distrito => distrito.Nombre)
            .ToListAsync(cancellationToken);

        var tareas = distritos.Select(
            distrito => CalcularBalanceAsync(
                distrito,
                cancellationToken));

        var resultados = await Task.WhenAll(tareas);

        return resultados
            .OrderByDescending(resultado =>
                resultado.IndiceCarga)
            .ToList();
    }

    public async Task<BalanceDistritoResponse?>
        ObtenerPorDistritoAsync(
            string distritoId,
            CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(distritoId))
        {
            return null;
        }

        var distritoNormalizado = distritoId
            .Trim()
            .ToUpperInvariant();

        var distrito = await _mongoContext.Distritos
            .Find(distrito =>
                distrito.DistritoId == distritoNormalizado)
            .FirstOrDefaultAsync(cancellationToken);

        if (distrito is null)
        {
            return null;
        }

        return await CalcularBalanceAsync(
            distrito,
            cancellationToken);
    }

    private async Task<BalanceDistritoResponse>
        CalcularBalanceAsync(
            DistritoOperativo distrito,
            CancellationToken cancellationToken)
    {
        /*
         * Consideramos activas las emergencias que todavía
         * están recibidas o en procesamiento.
         */
        var filtroDistrito =
            Builders<EventoEmergencia>.Filter.Eq(
                evento => evento.DistritoId,
                distrito.DistritoId);

        var estadosActivos = new[]
        {
            EstadoEmergencia.Recibida,
            EstadoEmergencia.EnProcesamiento
        };

        var filtroEstado =
            Builders<EventoEmergencia>.Filter.In(
                evento => evento.Estado,
                estadosActivos);

        var filtroBase =
            filtroDistrito & filtroEstado;

        var filtroCriticas =
            filtroBase &
            Builders<EventoEmergencia>.Filter.Eq(
                evento => evento.Prioridad,
                PrioridadEmergencia.Critica);

        var filtroAmbulancias =
            filtroBase &
            Builders<EventoEmergencia>.Filter.AnyEq(
                evento => evento.ServiciosRequeridos,
                ServicioEmergencia.Ambulancia);

        var filtroPolicia =
            filtroBase &
            Builders<EventoEmergencia>.Filter.AnyEq(
                evento => evento.ServiciosRequeridos,
                ServicioEmergencia.Policia);

        var filtroBomberos =
            filtroBase &
            Builders<EventoEmergencia>.Filter.AnyEq(
                evento => evento.ServiciosRequeridos,
                ServicioEmergencia.Bomberos);

        var filtroRescate =
            filtroBase &
            Builders<EventoEmergencia>.Filter.AnyEq(
                evento => evento.ServiciosRequeridos,
                ServicioEmergencia.Rescate);

        /*
         * Las consultas se ejecutan simultáneamente.
         * MongoDB realiza los conteos, no descargamos todos
         * los documentos a la memoria de la API.
         */
        var llamadasTask =
            _mongoContext.Emergencias.CountDocumentsAsync(
                filtroBase,
                cancellationToken: cancellationToken);

        var criticasTask =
            _mongoContext.Emergencias.CountDocumentsAsync(
                filtroCriticas,
                cancellationToken: cancellationToken);

        var ambulanciasTask =
            _mongoContext.Emergencias.CountDocumentsAsync(
                filtroAmbulancias,
                cancellationToken: cancellationToken);

        var policiaTask =
            _mongoContext.Emergencias.CountDocumentsAsync(
                filtroPolicia,
                cancellationToken: cancellationToken);

        var bomberosTask =
            _mongoContext.Emergencias.CountDocumentsAsync(
                filtroBomberos,
                cancellationToken: cancellationToken);

        var rescateTask =
            _mongoContext.Emergencias.CountDocumentsAsync(
                filtroRescate,
                cancellationToken: cancellationToken);

        await Task.WhenAll(
            llamadasTask,
            criticasTask,
            ambulanciasTask,
            policiaTask,
            bomberosTask,
            rescateTask);

        var demandaAmbulancias =
            await ambulanciasTask;

        var demandaPolicia =
            await policiaTask;

        var demandaBomberos =
            await bomberosTask;

        var demandaRescate =
            await rescateTask;

        var demandaTotal =
            demandaAmbulancias +
            demandaPolicia +
            demandaBomberos +
            demandaRescate;

        var unidadesDisponiblesTotal =
            distrito.AmbulanciasDisponibles +
            distrito.PatrullasDisponibles +
            distrito.BomberosDisponibles +
            distrito.UnidadesRescateDisponibles;

        var indiceCarga =
            unidadesDisponiblesTotal == 0
                ? demandaTotal > 0
                    ? double.MaxValue
                    : 0
                : (double)demandaTotal /
                  unidadesDisponiblesTotal;

        var estadoCarga =
            CalcularEstadoCarga(indiceCarga);

        _logger.LogInformation(
            "Balance calculado para {Distrito}. " +
            "Llamadas: {Llamadas}, demanda: {Demanda}, " +
            "unidades: {Unidades}, estado: {Estado}",
            distrito.DistritoId,
            await llamadasTask,
            demandaTotal,
            unidadesDisponiblesTotal,
            estadoCarga);

        return new BalanceDistritoResponse
        {
            DistritoId = distrito.DistritoId,

            Nombre = distrito.Nombre,

            LlamadasActivas =
                await llamadasTask,

            EmergenciasCriticas =
                await criticasTask,

            Ambulancias = new DemandaServicioResponse
            {
                Solicitadas = demandaAmbulancias,
                Disponibles =
                    distrito.AmbulanciasDisponibles
            },

            Policia = new DemandaServicioResponse
            {
                Solicitadas = demandaPolicia,
                Disponibles =
                    distrito.PatrullasDisponibles
            },

            Bomberos = new DemandaServicioResponse
            {
                Solicitadas = demandaBomberos,
                Disponibles =
                    distrito.BomberosDisponibles
            },

            Rescate = new DemandaServicioResponse
            {
                Solicitadas = demandaRescate,
                Disponibles =
                    distrito.UnidadesRescateDisponibles
            },

            DemandaTotal = demandaTotal,

            UnidadesDisponiblesTotal =
                unidadesDisponiblesTotal,

            IndiceCarga =
                indiceCarga == double.MaxValue
                    ? 999
                    : Math.Round(indiceCarga, 2),

            EstadoCarga = estadoCarga,

            CalculadoEnUtc = DateTime.UtcNow
        };
    }

    private static string CalcularEstadoCarga(
        double indiceCarga)
    {
        if (indiceCarga <= 0.70)
        {
            return "Normal";
        }

        if (indiceCarga <= 1.00)
        {
            return "Alerta";
        }

        return "Saturado";
    }
}