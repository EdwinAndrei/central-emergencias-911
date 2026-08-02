using CentralEmergencias.Shared.Models;

namespace CentralEmergencias.Api.Kafka;

public interface IKafkaProducer
{
    Task<ResultadoPublicacionKafka> PublicarAsync(
        EventoEmergencia evento,
        CancellationToken cancellationToken = default);
}

public sealed record ResultadoPublicacionKafka(
    string Topic,
    int Particion,
    long Offset);