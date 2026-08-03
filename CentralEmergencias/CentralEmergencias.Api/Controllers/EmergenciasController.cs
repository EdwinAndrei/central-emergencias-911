using System.Diagnostics;
using CentralEmergencias.Api.Data;
using CentralEmergencias.Api.Dtos;
using CentralEmergencias.Api.Kafka;
using CentralEmergencias.Api.Services;
using CentralEmergencias.Shared.Enums;
using CentralEmergencias.Shared.Models;
using Confluent.Kafka;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace CentralEmergencias.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class EmergenciasController : ControllerBase
{
    private readonly IKafkaProducer _kafkaProducer;
    private readonly IGeneradorEmergencias _generadorEmergencias;
    private readonly MongoReadContext _mongoContext;
    private readonly IEmergenciasConsultaService
    _emergenciasConsultaService;
    private readonly ILogger<EmergenciasController> _logger;

    public EmergenciasController(
     IKafkaProducer kafkaProducer,
     IGeneradorEmergencias generadorEmergencias,
     MongoReadContext mongoContext,
     IEmergenciasConsultaService emergenciasConsultaService,
     ILogger<EmergenciasController> logger)
    {
        _kafkaProducer = kafkaProducer;
        _generadorEmergencias = generadorEmergencias;
        _mongoContext = mongoContext;
        _emergenciasConsultaService =
            emergenciasConsultaService;
        _logger = logger;
    }


    // =========================================================
    // LISTAR EMERGENCIAS CON FILTROS Y PAGINACIÓN
    // GET /api/emergencias
    // =========================================================

    [HttpGet]
    [ProducesResponseType(
        typeof(EmergenciasPaginadasResponse),
        StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerEmergencias(
        [FromQuery] ConsultarEmergenciasRequest request,
        CancellationToken cancellationToken)
    {
        var resultado =
            await _emergenciasConsultaService.ObtenerAsync(
                request,
                cancellationToken);

        return Ok(resultado);
    }

    // =========================================================
    // CONSULTAR EMERGENCIA POR NÚMERO DE REPORTE
    // GET /api/emergencias/{numeroReporte}
    // =========================================================

    [HttpGet("{numeroReporte}")]
    [ProducesResponseType(
        typeof(EventoEmergencia),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerEmergenciaPorNumeroReporte(
        string numeroReporte,
        CancellationToken cancellationToken)
    {
        var emergencia =
            await _emergenciasConsultaService
                .ObtenerPorNumeroReporteAsync(
                    numeroReporte,
                    cancellationToken);

        if (emergencia is null)
        {
            return NotFound(new
            {
                mensaje =
                    "No se encontró la emergencia solicitada.",

                numeroReporte
            });
        }

        return Ok(emergencia);
    }


    // =========================================================
    // ENVÍO INDIVIDUAL
    // POST /api/emergencias
    // =========================================================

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
                499,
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

    // =========================================================
    // ENVÍO MASIVO
    // POST /api/emergencias/lote
    // =========================================================

    [HttpPost("lote")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GenerarLote(
        [FromBody] GenerarLoteRequest request,
        CancellationToken cancellationToken)
    {
        var cronometro = Stopwatch.StartNew();

        // Materializar la secuencia en una lista con tipo concreto
        var eventos = (_generadorEmergencias.GenerarLote(request) as IEnumerable<EventoEmergencia>)
                      ?.ToList()
                      ?? throw new InvalidOperationException("GenerarLote debe devolver IEnumerable<EventoEmergencia>");

        // Usar la propiedad Count de la lista (no la extensión genérica)
        var publicaciones =
            new List<ResultadoPublicacionKafka>(eventos.Count);

        try
        {
            /*
             * Publicamos los eventos en bloques de 250.
             * Esto evita crear miles de tareas simultáneas.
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

            var throughput =
                publicaciones.Count / segundos;

            var distribucionParticiones =
                publicaciones
                    .GroupBy(resultado => resultado.Particion)
                    .OrderBy(grupo => grupo.Key)
                    .Select(grupo => new
                    {
                        particion = grupo.Key,
                        mensajes = grupo.Count()
                    })
                    .ToList();

            _logger.LogInformation(
                "Lote publicado. Cantidad: {Cantidad}, " +
                "escenario: {Escenario}, tiempo: {Tiempo}s, " +
                "throughput: {Throughput} eventos/s",
                publicaciones.Count,
                request.Escenario,
                Math.Round(segundos, 3),
                Math.Round(throughput, 2));

            return Accepted(new
            {
                mensaje =
                    "El lote fue publicado correctamente en Kafka.",

                escenario = request.Escenario.ToString(),

                distritoSolicitado =
                    string.IsNullOrWhiteSpace(request.DistritoId)
                        ? "Distribución automática"
                        : request.DistritoId
                            .Trim()
                            .ToUpperInvariant(),

                cantidadSolicitada = request.Cantidad,

                cantidadPublicada = publicaciones.Count,

                tiempoSegundos = Math.Round(segundos, 3),

                eventosPorSegundo =
                    Math.Round(throughput, 2),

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
                499,
                new
                {
                    mensaje =
                        "La publicación del lote fue cancelada.",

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

    // =========================================================
    // ACTUALIZAR ESTADO
    // PATCH /api/emergencias/{numeroReporte}/estado
    // =========================================================

    [HttpPatch("{numeroReporte}/estado")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActualizarEstado(
        string numeroReporte,
        [FromBody] ActualizarEstadoRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(numeroReporte))
        {
            return BadRequest(new
            {
                mensaje =
                    "El número de reporte es obligatorio."
            });
        }

        if (request.Estado is null)
        {
            return BadRequest(new
            {
                mensaje =
                    "Debe proporcionar un estado."
            });
        }

        var estadoPermitido =
            request.Estado == EstadoEmergencia.Atendida ||
            request.Estado == EstadoEmergencia.Cerrada ||
            request.Estado == EstadoEmergencia.Rechazada;

        if (!estadoPermitido)
        {
            return BadRequest(new
            {
                mensaje =
                    "El estado solamente puede ser " +
                    "Atendida, Cerrada o Rechazada."
            });
        }

        var reporteNormalizado = numeroReporte
            .Trim()
            .ToUpperInvariant();

        var filtro =
            Builders<EventoEmergencia>.Filter.Eq(
                evento => evento.NumeroReporte,
                reporteNormalizado);

        var actualizacion =
            Builders<EventoEmergencia>.Update.Set(
                evento => evento.Estado,
                request.Estado.Value);

        var resultado =
            await _mongoContext.Emergencias.UpdateOneAsync(
                filtro,
                actualizacion,
                cancellationToken: cancellationToken);

        if (resultado.MatchedCount == 0)
        {
            return NotFound(new
            {
                mensaje =
                    "No se encontró la emergencia solicitada.",

                numeroReporte = reporteNormalizado
            });
        }

        _logger.LogInformation(
            "Emergencia {NumeroReporte} actualizada al estado {Estado}",
            reporteNormalizado,
            request.Estado.Value);

        return Ok(new
        {
            mensaje =
                "El estado de la emergencia fue actualizado.",

            numeroReporte = reporteNormalizado,

            estado = request.Estado.Value.ToString()
        });
    }

    // =========================================================
    // MÉTODOS PRIVADOS
    // =========================================================

    private static string GenerarNumeroReporte()
    {
        var codigo = Guid.NewGuid()
            .ToString("N")[..6]
            .ToUpperInvariant();

        return
            $"EMG-{DateTime.UtcNow:yyyyMMddHHmmss}-{codigo}";
    }
}