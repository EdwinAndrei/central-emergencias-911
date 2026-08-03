namespace CentralEmergencias.Shared.Models;

public sealed class DistritoOperativo
{
    public string DistritoId { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

    public int AmbulanciasDisponibles { get; set; }

    public int PatrullasDisponibles { get; set; }

    public int BomberosDisponibles { get; set; }

    public int UnidadesRescateDisponibles { get; set; }
}