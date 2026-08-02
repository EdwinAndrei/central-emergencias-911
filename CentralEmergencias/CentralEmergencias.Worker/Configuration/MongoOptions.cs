namespace CentralEmergencias.Worker.Configuration;

public sealed class MongoOptions
{
    public const string SectionName = "MongoDb";

    public string ConnectionString { get; set; } = string.Empty;

    public string DatabaseName { get; set; } = "central_emergencias";

    public string EmergenciasCollection { get; set; } = "emergencias";

    public string InvalidosCollection { get; set; } = "eventos_invalidos";
}