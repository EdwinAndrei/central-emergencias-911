using System.ComponentModel.DataAnnotations;
using CentralEmergencias.Shared.Enums;

namespace CentralEmergencias.Api.Dtos;

public sealed class ActualizarEstadoRequest
{
    [Required(ErrorMessage = "El estado es obligatorio.")]
    public EstadoEmergencia? Estado { get; set; }
}