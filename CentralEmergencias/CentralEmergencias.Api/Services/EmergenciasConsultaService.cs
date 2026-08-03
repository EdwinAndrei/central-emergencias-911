using CentralEmergencias.Api.Data;
using CentralEmergencias.Api.Dtos;
using CentralEmergencias.Shared.Models;
using MongoDB.Driver;

namespace CentralEmergencias.Api.Services;

public sealed class EmergenciasConsultaService
    : IEmergenciasConsultaService
{
    private readonly MongoReadContext _mongoContext;

    public EmergenciasConsultaService(
        MongoReadContext mongoContext)
    {
        _mongoContext = mongoContext;
    }

    public async Task<EmergenciasPaginadasResponse> ObtenerAsync(
        ConsultarEmergenciasRequest request,
        CancellationToken cancellationToken = default)
    {
        var pagina = Math.Max(request.Pagina, 1);

        var tamanoPagina = Math.Clamp(
            request.TamanoPagina,
            1,
            100);

        var filtros =
            new List<FilterDefinition<EventoEmergencia>>();

        if (!string.IsNullOrWhiteSpace(request.DistritoId))
        {
            var distrito = request.DistritoId
                .Trim()
                .ToUpperInvariant();

            filtros.Add(
                Builders<EventoEmergencia>.Filter.Eq(
                    emergencia => emergencia.DistritoId,
                    distrito));
        }

        if (request.Tipo.HasValue)
        {
            filtros.Add(
                Builders<EventoEmergencia>.Filter.Eq(
                    emergencia => emergencia.Tipo,
                    request.Tipo.Value));
        }

        if (request.Prioridad.HasValue)
        {
            filtros.Add(
                Builders<EventoEmergencia>.Filter.Eq(
                    emergencia => emergencia.Prioridad,
                    request.Prioridad.Value));
        }

        if (request.Estado.HasValue)
        {
            filtros.Add(
                Builders<EventoEmergencia>.Filter.Eq(
                    emergencia => emergencia.Estado,
                    request.Estado.Value));
        }

        if (!string.IsNullOrWhiteSpace(request.Buscar))
        {
            var texto = request.Buscar.Trim();

            var filtroBusqueda =
                Builders<EventoEmergencia>.Filter.Regex(
                    emergencia => emergencia.NumeroReporte,
                    new MongoDB.Bson.BsonRegularExpression(
                        texto,
                        "i"))
                |
                Builders<EventoEmergencia>.Filter.Regex(
                    emergencia =>
                        emergencia.Ubicacion.Direccion,
                    new MongoDB.Bson.BsonRegularExpression(
                        texto,
                        "i"))
                |
                Builders<EventoEmergencia>.Filter.Regex(
                    emergencia => emergencia.Descripcion,
                    new MongoDB.Bson.BsonRegularExpression(
                        texto,
                        "i"));

            filtros.Add(filtroBusqueda);
        }

        var filtroFinal = filtros.Count == 0
            ? Builders<EventoEmergencia>.Filter.Empty
            : Builders<EventoEmergencia>.Filter.And(filtros);

        var totalRegistros =
            await _mongoContext.Emergencias.CountDocumentsAsync(
                filtroFinal,
                cancellationToken: cancellationToken);

        var documentos = await _mongoContext.Emergencias
            .Find(filtroFinal)
            .SortByDescending(
                emergencia => emergencia.FechaHoraUtc)
            .Skip((pagina - 1) * tamanoPagina)
            .Limit(tamanoPagina)
            .ToListAsync(cancellationToken);

        var emergencias = documentos
            .Select(MapearResumen)
            .ToList();

        var totalPaginas = totalRegistros == 0
            ? 0
            : (int)Math.Ceiling(
                totalRegistros / (double)tamanoPagina);

        return new EmergenciasPaginadasResponse
        {
            Emergencias = emergencias,
            TotalRegistros = totalRegistros,
            PaginaActual = pagina,
            TamanoPagina = tamanoPagina,
            TotalPaginas = totalPaginas
        };
    }

    public async Task<EventoEmergencia?>
        ObtenerPorNumeroReporteAsync(
            string numeroReporte,
            CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(numeroReporte))
        {
            return null;
        }

        var reporteNormalizado = numeroReporte
            .Trim()
            .ToUpperInvariant();

        return await _mongoContext.Emergencias
            .Find(
                emergencia =>
                    emergencia.NumeroReporte ==
                    reporteNormalizado)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static EmergenciaResumenResponse MapearResumen(
        EventoEmergencia emergencia)
    {
        return new EmergenciaResumenResponse
        {
            IdEvento = emergencia.IdEvento,

            NumeroReporte = emergencia.NumeroReporte,

            FechaHoraUtc = emergencia.FechaHoraUtc,

            DistritoId = emergencia.DistritoId,

            Tipo = emergencia.Tipo.ToString(),

            Prioridad = emergencia.Prioridad.ToString(),

            Estado = emergencia.Estado.ToString(),

            CantidadHeridos = emergencia.CantidadHeridos,

            Direccion = emergencia.Ubicacion.Direccion,

            ServiciosRequeridos = emergencia
                .ServiciosRequeridos
                .Select(servicio => servicio.ToString())
                .ToList()
        };
    }
}