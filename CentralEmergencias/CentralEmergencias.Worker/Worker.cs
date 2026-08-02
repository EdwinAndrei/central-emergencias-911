using System.Text.Json;
using System.Text.Json.Serialization;
using CentralEmergencias.Shared.Enums;
using CentralEmergencias.Shared.Models;
using CentralEmergencias.Worker.Configuration;
using CentralEmergencias.Worker.Data;
using CentralEmergencias.Worker.Models;
using Confluent.Kafka;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace CentralEmergencias.Worker;

public sealed class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly KafkaOptions _kafkaOptions;
    private readonly MongoDbContext _mongoDbContext;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true,
            Converters =
            {
                new JsonStringEnumConverter()
            }
        };

    public Worker(
        ILogger<Worker> logger,
        IOptions<KafkaOptions> kafkaOptions,
        MongoDbContext mongoDbContext)
    {
        _logger = logger;
        _kafkaOptions = kafkaOptions.Value;
        _mongoDbContext = mongoDbContext;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        await _mongoDbContext.CrearIndicesAsync(stoppingToken);

        var consumerConfig = new ConsumerConfig
        {
            BootstrapServers = _kafkaOptions.BootstrapServers,
            GroupId = _kafkaOptions.GroupId,

            // Si el grupo todavía no tiene offsets,
            // comienza desde los mensajes más antiguos.
            AutoOffsetReset = AutoOffsetReset.Earliest,

            // Confirmaremos manualmente después de guardar en MongoDB.
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<string, string>(
                consumerConfig)
            .SetErrorHandler((_, error) =>
            {
                _logger.LogError(
                    "Error de Kafka: {Reason}",
                    error.Reason);
            })
            .Build();

        consumer.Subscribe(_kafkaOptions.TopicEmergencias);

        _logger.LogInformation(
            "Worker escuchando el topic {Topic} con el grupo {GroupId}",
            _kafkaOptions.TopicEmergencias,
            _kafkaOptions.GroupId);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConsumeResult<string, string> resultado;

                try
                {
                    resultado = consumer.Consume(stoppingToken);
                }
                catch (ConsumeException ex)
                {
                    _logger.LogError(
                        ex,
                        "Error consumiendo un mensaje de Kafka.");

                    continue;
                }

                try
                {
                    await ProcesarMensajeAsync(
                        resultado,
                        stoppingToken);

                    // Solo confirmamos el offset cuando el mensaje
                    // ya fue procesado correctamente.
                    consumer.Commit(resultado);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "No se confirmó el offset {Offset}. El mensaje podrá procesarse nuevamente.",
                        resultado.Offset.Value);

                    await Task.Delay(
                        TimeSpan.FromSeconds(2),
                        stoppingToken);
                }
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation(
                "Se solicitó detener el Worker.");
        }
        finally
        {
            consumer.Close();
        }
    }

    private async Task ProcesarMensajeAsync(
        ConsumeResult<string, string> resultado,
        CancellationToken cancellationToken)
    {
        EventoEmergencia? evento;

        try
        {
            evento = JsonSerializer.Deserialize<EventoEmergencia>(
                resultado.Message.Value,
                JsonOptions);
        }
        catch (JsonException ex)
        {
            await GuardarEventoInvalidoAsync(
                resultado,
                $"JSON malformado: {ex.Message}",
                cancellationToken);

            _logger.LogWarning(
                "Mensaje inválido almacenado. Partición: {Particion}, offset: {Offset}",
                resultado.Partition.Value,
                resultado.Offset.Value);

            return;
        }

        if (!EsEventoValido(evento, out var motivo))
        {
            await GuardarEventoInvalidoAsync(
                resultado,
                motivo,
                cancellationToken);

            _logger.LogWarning(
                "Evento rechazado por el ETL: {Motivo}",
                motivo);

            return;
        }

        TransformarEvento(evento!);

        try
        {
            await _mongoDbContext.Emergencias.InsertOneAsync(
                evento,
                cancellationToken: cancellationToken);

            _logger.LogInformation(
                "Emergencia {NumeroReporte} guardada. Distrito: {Distrito}",
                evento!.NumeroReporte,
                evento.DistritoId);
        }
        catch (MongoWriteException ex)
            when (ex.WriteError?.Code == 11000)
        {
            // No es un fallo crítico: el evento ya existe.
            _logger.LogWarning(
                "Evento duplicado ignorado. IdEvento: {IdEvento}",
                evento!.IdEvento);
        }
    }

    private async Task GuardarEventoInvalidoAsync(
        ConsumeResult<string, string> resultado,
        string motivo,
        CancellationToken cancellationToken)
    {
        var eventoInvalido = new EventoInvalido
        {
            Topic = resultado.Topic,
            Particion = resultado.Partition.Value,
            Offset = resultado.Offset.Value,
            ClaveKafka = resultado.Message.Key,
            ContenidoOriginal = resultado.Message.Value,
            Motivo = motivo,
            FechaDeteccionUtc = DateTime.UtcNow
        };

        await _mongoDbContext.EventosInvalidos.InsertOneAsync(
            eventoInvalido,
            cancellationToken: cancellationToken);
    }

    private static bool EsEventoValido(
        EventoEmergencia? evento,
        out string motivo)
    {
        if (evento is null)
        {
            motivo = "El contenido no pudo convertirse en un evento.";
            return false;
        }

        if (evento.IdEvento == Guid.Empty)
        {
            motivo = "El IdEvento está vacío.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(evento.NumeroReporte))
        {
            motivo = "El número de reporte está vacío.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(evento.DistritoId))
        {
            motivo = "El distrito está vacío.";
            return false;
        }

        if (evento.FechaHoraUtc == default)
        {
            motivo = "La fecha y hora no son válidas.";
            return false;
        }

        if (evento.Ubicacion is null ||
            string.IsNullOrWhiteSpace(evento.Ubicacion.Direccion))
        {
            motivo = "La ubicación no es válida.";
            return false;
        }

        if (evento.CantidadHeridos < 0)
        {
            motivo = "La cantidad de heridos no puede ser negativa.";
            return false;
        }

        motivo = string.Empty;
        return true;
    }

    private static void TransformarEvento(
        EventoEmergencia evento)
    {
        evento.DistritoId = evento.DistritoId
            .Trim()
            .ToUpperInvariant();

        evento.NumeroReporte = evento.NumeroReporte
            .Trim()
            .ToUpperInvariant();

        evento.Descripcion = evento.Descripcion.Trim();

        evento.Ubicacion.Direccion =
            evento.Ubicacion.Direccion.Trim();

        evento.Ubicacion.Ciudad =
            evento.Ubicacion.Ciudad.Trim();

        evento.Estado = EstadoEmergencia.EnProcesamiento;
    }
}