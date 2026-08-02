using CentralEmergencias.Api.Dtos;
using CentralEmergencias.Api.Kafka;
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
    private readonly ILogger<EmergenciasController> _logger;

    public EmergenciasController(
        IKafkaProducer kafkaProducer,
        ILogger<EmergenciasController> logger)
    {
        _kafkaProducer = kafkaProducer;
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
                "Emergencia {NumeroReporte} publicada en Kafka. Topic: {Topic}, partición: {Particion}, offset: {Offset}",
                evento.NumeroReporte,
                publicacion.Topic,
                publicacion.Particion,
                publicacion.Offset);

            return Accepted(new
            {
                mensaje = "La emergencia fue publicada correctamente en Kafka.",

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
                    mensaje = "El servicio de mensajería no está disponible.",
                    numeroReporte = evento.NumeroReporte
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