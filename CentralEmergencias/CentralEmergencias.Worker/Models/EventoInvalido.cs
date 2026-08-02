namespace CentralEmergencias.Worker.Models;

public sealed class EventoInvalido
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Topic { get; set; } = string.Empty;

    public int Particion { get; set; }

    public long Offset { get; set; }

    public string? ClaveKafka { get; set; }

    public string ContenidoOriginal { get; set; } = string.Empty;

    public string Motivo { get; set; } = string.Empty;

    public DateTime FechaDeteccionUtc { get; set; } = DateTime.UtcNow;
}