using CentralEmergencias.Api.Dtos;
using CentralEmergencias.Shared.Enums;
using CentralEmergencias.Shared.Models;
using Microsoft.AspNetCore.Mvc;

namespace CentralEmergencias.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class EmergenciasController : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult CrearEmergencia(
        [FromBody] CrearEmergenciaRequest request)
    {
        var evento = new EventoEmergencia
        {
            IdEvento = Guid.NewGuid(),

            NumeroReporte = GenerarNumeroReporte(),

            FechaHoraUtc = DateTime.UtcNow,

            DistritoId = request.DistritoId.Trim().ToUpperInvariant(),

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

        // Temporalmente devolvemos el evento.
        // Después será publicado en Kafka.
        return Accepted(new
        {
            mensaje = "La emergencia fue validada y aceptada.",
            topicDestino = "emergencias",
            evento
        });
    }

    private static string GenerarNumeroReporte()
    {
        var codigo = Guid.NewGuid()
            .ToString("N")[..6]
            .ToUpperInvariant();

        return $"EMG-{DateTime.UtcNow:yyyyMMddHHmmss}-{codigo}";
    }
}