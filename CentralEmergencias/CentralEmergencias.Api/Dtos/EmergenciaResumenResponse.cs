namespace CentralEmergencias.Api.Dtos;

public sealed class EmergenciaResumenResponse
{
    public Guid IdEvento { get; set; }

    public string NumeroReporte { get; set; } = string.Empty;

    public DateTime FechaHoraUtc { get; set; }

    public string DistritoId { get; set; } = string.Empty;

    public string Tipo { get; set; } = string.Empty;

    public string Prioridad { get; set; } = string.Empty;

    public string Estado { get; set; } = string.Empty;

    public int CantidadHeridos { get; set; }

    public string Direccion { get; set; } = string.Empty;

    public List<string> ServiciosRequeridos { get; set; } = [];
}
