using System.ComponentModel.DataAnnotations;
using CentralEmergencias.Shared.Enums;

namespace CentralEmergencias.Api.Dtos;

public sealed class CrearEmergenciaRequest
{
    [Required(ErrorMessage = "El distrito es obligatorio.")]
    [MinLength(2, ErrorMessage = "El identificador del distrito no es válido.")]
    public string DistritoId { get; set; } = string.Empty;

    [Required(ErrorMessage = "El tipo de emergencia es obligatorio.")]
    public TipoEmergencia? Tipo { get; set; }

    [Required(ErrorMessage = "La prioridad es obligatoria.")]
    public PrioridadEmergencia? Prioridad { get; set; }

    [MinLength(1, ErrorMessage = "Debe seleccionar al menos un servicio.")]
    public List<ServicioEmergencia> ServiciosRequeridos { get; set; } = [];

    [Required(ErrorMessage = "La ubicación es obligatoria.")]
    public UbicacionRequest Ubicacion { get; set; } = new();

    [Range(0, 1000, ErrorMessage = "La cantidad de heridos no puede ser negativa.")]
    public int CantidadHeridos { get; set; }

    [Required(ErrorMessage = "La descripción es obligatoria.")]
    [MinLength(10, ErrorMessage = "La descripción debe contener al menos 10 caracteres.")]
    [MaxLength(500, ErrorMessage = "La descripción no puede superar 500 caracteres.")]
    public string Descripcion { get; set; } = string.Empty;

    public DatosReportanteRequest? Reportante { get; set; }
}

public sealed class UbicacionRequest
{
    [Required(ErrorMessage = "La dirección es obligatoria.")]
    [MinLength(5, ErrorMessage = "La dirección debe contener al menos 5 caracteres.")]
    public string Direccion { get; set; } = string.Empty;

    [Required(ErrorMessage = "La ciudad es obligatoria.")]
    public string Ciudad { get; set; } = string.Empty;

    [Range(-90, 90, ErrorMessage = "La latitud debe estar entre -90 y 90.")]
    public double? Latitud { get; set; }

    [Range(-180, 180, ErrorMessage = "La longitud debe estar entre -180 y 180.")]
    public double? Longitud { get; set; }
}

public sealed class DatosReportanteRequest
{
    [MaxLength(80)]
    public string? Nombre { get; set; }

    [MaxLength(80)]
    public string? Apellido { get; set; }

    [Range(0, 120, ErrorMessage = "La edad debe estar entre 0 y 120.")]
    public int? Edad { get; set; }

    [MaxLength(20)]
    public string? Telefono { get; set; }
}