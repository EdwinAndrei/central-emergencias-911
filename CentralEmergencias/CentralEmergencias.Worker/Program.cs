using CentralEmergencias.Worker;
using CentralEmergencias.Worker.Configuration;
using CentralEmergencias.Worker.Data;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;

var builder = Host.CreateApplicationBuilder(args);

// Define cómo se almacenarán todos los Guid en MongoDB.
// Standard utiliza la representación moderna y compatible.
BsonSerializer.RegisterSerializer(
    new GuidSerializer(GuidRepresentation.Standard));

var conventions = new ConventionPack
{
    // Guarda las propiedades en camelCase:
    // IdEvento -> idEvento
    new CamelCaseElementNameConvention(),

    // Guarda los enums como texto:
    // Critica en lugar de 3
    new EnumRepresentationConvention(BsonType.String)
};

ConventionRegistry.Register(
    "CentralEmergenciasConventions",
    conventions,
    _ => true);

builder.Services.Configure<KafkaOptions>(
    builder.Configuration.GetSection(
        KafkaOptions.SectionName));

builder.Services.Configure<MongoOptions>(
    builder.Configuration.GetSection(
        MongoOptions.SectionName));

builder.Services.AddSingleton<MongoDbContext>();

builder.Services.AddHostedService<Worker>();

var host = builder.Build();

host.Run();
