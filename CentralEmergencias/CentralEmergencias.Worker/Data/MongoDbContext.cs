using CentralEmergencias.Shared.Models;
using CentralEmergencias.Worker.Configuration;
using CentralEmergencias.Worker.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace CentralEmergencias.Worker.Data;

public sealed class MongoDbContext
{
    public IMongoCollection<EventoEmergencia> Emergencias { get; }

    public IMongoCollection<EventoInvalido> EventosInvalidos { get; }

    public MongoDbContext(IOptions<MongoOptions> mongoOptions)
    {
        var options = mongoOptions.Value;

        if (string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            throw new InvalidOperationException(
                "No se configuró la conexión de MongoDB.");
        }

        var client = new MongoClient(options.ConnectionString);

        var database = client.GetDatabase(options.DatabaseName);

        Emergencias = database.GetCollection<EventoEmergencia>(
            options.EmergenciasCollection);

        EventosInvalidos = database.GetCollection<EventoInvalido>(
            options.InvalidosCollection);
    }

    public async Task CrearIndicesAsync(
        CancellationToken cancellationToken)
    {
        var indiceIdEvento = new CreateIndexModel<EventoEmergencia>(
            Builders<EventoEmergencia>.IndexKeys
                .Ascending(evento => evento.IdEvento),
            new CreateIndexOptions
            {
                Unique = true,
                Name = "ux_idEvento"
            });

        var indiceDistritoFecha = new CreateIndexModel<EventoEmergencia>(
            Builders<EventoEmergencia>.IndexKeys
                .Ascending(evento => evento.DistritoId)
                .Descending(evento => evento.FechaHoraUtc),
            new CreateIndexOptions
            {
                Name = "ix_distrito_fecha"
            });

        await Emergencias.Indexes.CreateManyAsync(
            new[]
            {
                indiceIdEvento,
                indiceDistritoFecha
            },
            cancellationToken: cancellationToken);
    }
}