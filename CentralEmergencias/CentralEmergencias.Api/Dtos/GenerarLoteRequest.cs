using System.ComponentModel.DataAnnotations;
using CentralEmergencias.Shared.Enums;

namespace CentralEmergencias.Api.Dtos;

public sealed class GenerarLoteRequest
{
    [Range(
        1,
        5000,
        ErrorMessage = "La cantidad debe estar entre 1 y 5000.")]
    public int Cantidad { get; set; } = 100;

    public EscenarioSimulacion Escenario { get; set; } =
        EscenarioSimulacion.Aleatorio;

    // Si se deja vacío, el generador repartirá los eventos
    // entre varios distritos.
    public string? DistritoId { get; set; }
}
