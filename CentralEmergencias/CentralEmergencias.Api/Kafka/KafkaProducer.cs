using System.Text.Json;
using System.Text.Json.Serialization;
using CentralEmergencias.Shared.Models;
using Confluent.Kafka;
using Microsoft.Extensions.Options;

namespace CentralEmergencias.Api.Kafka;

public sealed class KafkaProducer : IKafkaProducer, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly KafkaOptions _options;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web)
        {
            Converters =
            {
                new JsonStringEnumConverter()
            }
        };

    public KafkaProducer(IOptions<KafkaOptions> options)
    {
        _options = options.Value;

        if (string.IsNullOrWhiteSpace(_options.BootstrapServers))
        {
            throw new InvalidOperationException(
                "No se configuraron los servidores de Kafka.");
        }

        var producerConfig = new ProducerConfig
        {
            BootstrapServers = _options.BootstrapServers,

            // Kafka confirma el mensaje después de que las réplicas
            // requeridas lo reciben.
            Acks = Acks.All,

            // Evita duplicados provocados por reintentos del productor.
            EnableIdempotence = true,

            MessageTimeoutMs = 10000
        };

        _producer = new ProducerBuilder<string, string>(
            producerConfig).Build();
    }

    public async Task<ResultadoPublicacionKafka> PublicarAsync(
        EventoEmergencia evento,
        CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(evento, JsonOptions);

        var mensaje = new Message<string, string>
        {
            // Todos los eventos del mismo distrito conservan su orden
            // porque usan la misma clave.
            Key = evento.DistritoId,

            Value = json
        };

        var resultado = await _producer.ProduceAsync(
            _options.TopicEmergencias,
            mensaje,
            cancellationToken);

        return new ResultadoPublicacionKafka(
            resultado.Topic,
            resultado.Partition.Value,
            resultado.Offset.Value);
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}