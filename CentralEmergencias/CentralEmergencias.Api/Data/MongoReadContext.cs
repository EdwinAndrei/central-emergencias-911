using CentralEmergencias.Api.Configuration;
using CentralEmergencias.Shared.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace CentralEmergencias.Api.Data;

public sealed class MongoReadContext
{
    public IMongoCollection<EventoEmergencia> Emergencias { get; }

    public IMongoCollection<DistritoOperativo> Distritos { get; }

    public MongoReadContext(
        IOptions<MongoOptions> mongoOptions)
    {
        var options = mongoOptions.Value;

        if (string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            throw new InvalidOperationException(
                "No se configuró la conexión de MongoDB en la API.");
        }

        var client = new MongoClient(
            options.ConnectionString);

        var database = client.GetDatabase(
            options.DatabaseName);

        Emergencias =
            database.GetCollection<EventoEmergencia>(
                options.EmergenciasCollection);

        Distritos =
            database.GetCollection<DistritoOperativo>(
                options.DistritosCollection);
    }

    public async Task InicializarDistritosAsync(
        CancellationToken cancellationToken = default)
    {
        var cantidad = await Distritos.CountDocumentsAsync(
            FilterDefinition<DistritoOperativo>.Empty,
            cancellationToken: cancellationToken);

        if (cantidad > 0)
        {
            return;
        }

        var distritos = new List<DistritoOperativo>
        {
            new()
            {
                DistritoId = "DISTRITO-CENTRAL",
                Nombre = "Distrito Central",
                AmbulanciasDisponibles = 15,
                PatrullasDisponibles = 24,
                BomberosDisponibles = 8,
                UnidadesRescateDisponibles = 5
            },
            new()
            {
                DistritoId = "DISTRITO-NORTE",
                Nombre = "Distrito Norte",
                AmbulanciasDisponibles = 9,
                PatrullasDisponibles = 14,
                BomberosDisponibles = 6,
                UnidadesRescateDisponibles = 3
            },
            new()
            {
                DistritoId = "DISTRITO-SUR",
                Nombre = "Distrito Sur",
                AmbulanciasDisponibles = 7,
                PatrullasDisponibles = 12,
                BomberosDisponibles = 5,
                UnidadesRescateDisponibles = 3
            },
            new()
            {
                DistritoId = "DISTRITO-ESTE",
                Nombre = "Distrito Este",
                AmbulanciasDisponibles = 6,
                PatrullasDisponibles = 10,
                BomberosDisponibles = 4,
                UnidadesRescateDisponibles = 2
            },
            new()
            {
                DistritoId = "DISTRITO-OESTE",
                Nombre = "Distrito Oeste",
                AmbulanciasDisponibles = 5,
                PatrullasDisponibles = 8,
                BomberosDisponibles = 4,
                UnidadesRescateDisponibles = 2
            }
        };

        await Distritos.InsertManyAsync(
            distritos,
            cancellationToken: cancellationToken);
    }
}