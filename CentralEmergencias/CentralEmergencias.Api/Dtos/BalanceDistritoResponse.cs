namespace CentralEmergencias.Api.Dtos;

public sealed class BalanceDistritoResponse
{
    public string DistritoId { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

    public long LlamadasActivas { get; set; }

    public long EmergenciasCriticas { get; set; }

    public DemandaServicioResponse Ambulancias { get; set; } = new();

    public DemandaServicioResponse Policia { get; set; } = new();

    public DemandaServicioResponse Bomberos { get; set; } = new();

    public DemandaServicioResponse Rescate { get; set; } = new();

    public long DemandaTotal { get; set; }

    public int UnidadesDisponiblesTotal { get; set; }

    public double IndiceCarga { get; set; }

    public string EstadoCarga { get; set; } = string.Empty;

    public DateTime CalculadoEnUtc { get; set; }
}

public sealed class DemandaServicioResponse
{
    public long Solicitadas { get; set; }

    public int Disponibles { get; set; }

    public long Diferencia =>
        Disponibles - Solicitadas;

    public bool Sobrecargado =>
        Solicitadas > Disponibles;
}