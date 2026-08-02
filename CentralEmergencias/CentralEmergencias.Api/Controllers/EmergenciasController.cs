using System.Diagnostics;
using CentralEmergencias.Api.Dtos;
using CentralEmergencias.Api.Kafka;
using CentralEmergencias.Api.Services;
using CentralEmergencias.Shared.Enums;
using CentralEmergencias.Shared.Models;
using Confluent.Kafka;
using Microsoft.AspNetCore.Mvc;

namespace CentralEmergencias.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class EmergenciasController : ControllerBase
{
    private readonly IKafkaProducer _kafkaProducer;
    private readonly GeneradorEmergencias _generadorEmergencias;
    private readonly ILogger<EmergenciasController> _logger;

    public EmergenciasController(
        IKafkaProducer kafkaProducer,
        GeneradorEmergencias generadorEmergencias,
        ILogger<EmergenciasController> logger)
    {
        _kafkaProducer = kafkaProducer;
        _generadorEmergencias = generadorEmergencias;
        _logger = logger;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> CrearEmergencia(
        [FromBody] CrearEmergenciaRequest request,
        CancellationToken cancellationToken)
    {
        var evento = new EventoEmergencia
        {
            IdEvento = Guid.NewGuid(),

            NumeroReporte = GenerarNumeroReporte(),

            FechaHoraUtc = DateTime.UtcNow,

            DistritoId = request.DistritoId
                .Trim()
                .ToUpperInvariant(),

            Tipo = request.Tipo!.Value,

            Prioridad = request.Prioridad!.Value,

            ServiciosRequeridos = request.ServiciosRequeridos,

            CantidadHeridos = request.CantidadHeridos,

            Descripcion = request.Descripcion.Trim(),

            Estado = EstadoEmergencia.Recibida,

            Origen = OrigenEvento.Individual,

            Ubicacion = new UbicacionEmergencia
            {
                Direccion = request.Ubicacion.Direccion.Trim(),
                Ciudad = request.Ubicacion.Ciudad.Trim(),
                Latitud = request.Ubicacion.Latitud,
                Longitud = request.Ubicacion.Longitud
            },

            Reportante = request.Reportante is null
                ? null
                : new DatosReportante
                {
                    Nombre = request.Reportante.Nombre?.Trim(),
                    Apellido = request.Reportante.Apellido?.Trim(),
                    Edad = request.Reportante.Edad,
                    Telefono = request.Reportante.Telefono?.Trim()
                }
        };

        try
        {
            var publicacion = await _kafkaProducer.PublicarAsync(
                evento,
                cancellationToken);

            _logger.LogInformation(
                "Emergencia {NumeroReporte} publicada en Kafka. " +
                "Topic: {Topic}, partición: {Particion}, offset: {Offset}",
                evento.NumeroReporte,
                publicacion.Topic,
                publicacion.Particion,
                publicacion.Offset);

            return Accepted(new
            {
                mensaje =
                    "La emergencia fue publicada correctamente en Kafka.",

                publicacion = new
                {
                    publicacion.Topic,
                    publicacion.Particion,
                    publicacion.Offset
                },

                evento
            });
        }
        catch (ProduceException<string, string> ex)
        {
            _logger.LogError(
                ex,
                "Kafka rechazó la emergencia {NumeroReporte}",
                evento.NumeroReporte);

            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new
                {
                    mensaje = "Kafka no pudo recibir la emergencia.",
                    detalle = ex.Error.Reason,
                    numeroReporte = evento.NumeroReporte
                });
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(
                "La publicación de la emergencia {NumeroReporte} fue cancelada.",
                evento.NumeroReporte);

            return StatusCode(
                StatusCodes.Status499ClientClosedRequest,
                new
                {
                    mensaje = "La solicitud fue cancelada.",
                    numeroReporte = evento.NumeroReporte
                });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error inesperado publicando la emergencia {NumeroReporte}",
                evento.NumeroReporte);

            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new
                {
                    mensaje =
                        "El servicio de mensajería no está disponible.",

                    numeroReporte = evento.NumeroReporte
                });
        }
    }

    [HttpPost("lote")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GenerarLote(
        [FromBody] GenerarLoteRequest request,
        CancellationToken cancellationToken)
    {
        var cronometro = Stopwatch.StartNew();

        var eventos = _generadorEmergencias.GenerarLote(request);

        var publicaciones = new List<ResultadoPublicacionKafka>(
            eventos.Count);

        try
        {
            /*
             * Publicamos en bloques de 250.
             *
             * Esto evita crear miles de tareas simultáneamente y
             * consumir demasiada memoria durante una prueba masiva.
             */
            foreach (var bloque in eventos.Chunk(250))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var tareas = bloque.Select(
                    evento => _kafkaProducer.PublicarAsync(
                        evento,
                        cancellationToken));

                var resultados = await Task.WhenAll(tareas);

                publicaciones.AddRange(resultados);
            }

            cronometro.Stop();

            var segundos = Math.Max(
                cronometro.Elapsed.TotalSeconds,
                0.001);

            var throughput = publicaciones.Count / segundos;

            var distribucionParticiones = publicaciones
                .GroupBy(resultado => resultado.Particion)
                .OrderBy(grupo => grupo.Key)
                .Select(grupo => new
                {
                    particion = grupo.Key,
                    mensajes = grupo.Count()
                })
                .ToList();

            _logger.LogInformation(
                "Lote publicado. Cantidad: {Cantidad}, escenario: {Escenario}, " +
                "tiempo: {Tiempo}s, throughput: {Throughput} eventos/s",
                publicaciones.Count,
                request.Escenario,
                Math.Round(segundos, 3),
                Math.Round(throughput, 2));

            return Accepted(new
            {
                mensaje =
                    "El lote fue publicado correctamente en Kafka.",

                escenario = request.Escenario.ToString(),

                distritoSolicitado = string.IsNullOrWhiteSpace(
                    request.DistritoId)
                        ? "Distribución automática"
                        : request.DistritoId
                            .Trim()
                            .ToUpperInvariant(),

                cantidadSolicitada = request.Cantidad,

                cantidadPublicada = publicaciones.Count,

                tiempoSegundos = Math.Round(segundos, 3),

                eventosPorSegundo = Math.Round(throughput, 2),

                distribucionParticiones
            });
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            cronometro.Stop();

            _logger.LogWarning(
                "La publicación del lote fue cancelada. " +
                "Se publicaron {Publicados} de {Solicitados} eventos.",
                publicaciones.Count,
                request.Cantidad);

            return StatusCode(
                StatusCodes.Status499ClientClosedRequest,
                new
                {
                    mensaje = "La publicación del lote fue cancelada.",
                    cantidadSolicitada = request.Cantidad,
                    cantidadPublicada = publicaciones.Count
                });
        }
        catch (ProduceException<string, string> ex)
        {
            cronometro.Stop();

            _logger.LogError(
                ex,
                "Kafka rechazó parte del lote de {Cantidad} emergencias.",
                request.Cantidad);

            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new
                {
                    mensaje =
                        "Kafka no pudo recibir completamente el lote.",

                    detalle = ex.Error.Reason,

                    cantidadSolicitada = request.Cantidad,

                    cantidadPublicada = publicaciones.Count
                });
        }
        catch (Exception ex)
        {
            cronometro.Stop();

            _logger.LogError(
                ex,
                "Error publicando un lote de {Cantidad} emergencias.",
                request.Cantidad);

            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new
                {
                    mensaje =
                        "No se pudo publicar completamente el lote.",

                    cantidadSolicitada = request.Cantidad,

                    cantidadPublicada = publicaciones.Count,

                    tiempoTranscurridoSegundos =
                        Math.Round(
                            cronometro.Elapsed.TotalSeconds,
                            3)
                });
        }
    }


    private static string GenerarNumeroReporte()
    {
        var codigo = Guid.NewGuid()
            .ToString("N")[..6]
            .ToUpperInvariant();

        return $"EMG-{DateTime.UtcNow:yyyyMMddHHmmss}-{codigo}";
    }
}