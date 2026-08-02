using CentralEmergencias.Shared.Enums;

namespace CentralEmergencias.Shared.Models;

public sealed class EventoEmergencia
{
    // Identificador técnico único para detectar duplicados.
    public Guid IdEvento { get; set; } = Guid.NewGuid();

    // Número visible para el operador, por ejemplo: EMG-20260801-0001.
    public string NumeroReporte { get; set; } = string.Empty;

    // Se usa UTC para evitar diferencias de horario entre contenedores.
    public DateTime FechaHoraUtc { get; set; } = DateTime.UtcNow;

    // Será importante para calcular el balance y particionar los datos.
    public string DistritoId { get; set; } = string.Empty;

    public TipoEmergencia Tipo { get; set; }

    public PrioridadEmergencia Prioridad { get; set; }

    // Una emergencia puede necesitar varios servicios al mismo tiempo.
    public List<ServicioEmergencia> ServiciosRequeridos { get; set; } = [];

    public UbicacionEmergencia Ubicacion { get; set; } = new();

    public int CantidadHeridos { get; set; }

    public string Descripcion { get; set; } = string.Empty;

    public EstadoEmergencia Estado { get; set; } =
        EstadoEmergencia.Recibida;

    // Indica si se creó manualmente o mediante el generador masivo.
    public OrigenEvento Origen { get; set; } =
        OrigenEvento.Individual;

    // Los datos personales son opcionales.
    public DatosReportante? Reportante { get; set; }
}

public sealed class UbicacionEmergencia
{
    public string Direccion { get; set; } = string.Empty;

    public string Ciudad { get; set; } = string.Empty;

    public double? Latitud { get; set; }

    public double? Longitud { get; set; }
}

public sealed class DatosReportante
{
    public string? Nombre { get; set; }

    public string? Apellido { get; set; }

    public int? Edad { get; set; }

    public string? Telefono { get; set; }
}