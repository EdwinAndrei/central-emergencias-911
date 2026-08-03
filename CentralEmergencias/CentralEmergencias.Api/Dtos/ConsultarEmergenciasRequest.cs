using CentralEmergencias.Shared.Enums;

namespace CentralEmergencias.Api.Dtos;

public sealed class ConsultarEmergenciasRequest
{
    public string? DistritoId { get; set; }

    public TipoEmergencia? Tipo { get; set; }

    public PrioridadEmergencia? Prioridad { get; set; }

    public EstadoEmergencia? Estado { get; set; }

    public string? Buscar { get; set; }

    public int Pagina { get; set; } = 1;

    public int TamanoPagina { get; set; } = 20;
}