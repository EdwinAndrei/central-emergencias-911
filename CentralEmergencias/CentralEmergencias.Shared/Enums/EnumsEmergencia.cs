using System.Text.Json.Serialization;

namespace CentralEmergencias.Shared.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TipoEmergencia
{
    AccidenteVial,
    Incendio,
    Robo,
    EmergenciaMedica,
    Violencia,
    DesastreNatural,
    Otro
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PrioridadEmergencia
{
    Baja,
    Media,
    Alta,
    Critica
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ServicioEmergencia
{
    Ambulancia,
    Policia,
    Bomberos,
    Rescate
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EstadoEmergencia
{
    Recibida,
    EnProcesamiento,
    Atendida,
    Cerrada,
    Rechazada
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OrigenEvento
{
    Individual,
    Lote
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EscenarioSimulacion
{
    Aleatorio,
    AccidenteMasivo,
    Tormenta,
    EventoMasivo
}
