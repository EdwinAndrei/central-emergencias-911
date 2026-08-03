using CentralEmergencias.Api.Configuration;
using CentralEmergencias.Api.Data;
using CentralEmergencias.Api.Kafka;
using CentralEmergencias.Api.Services;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;

var builder = WebApplication.CreateBuilder(args);

// =========================================================
// CONFIGURACIÓN DE SERIALIZACIÓN PARA MONGODB
// =========================================================

BsonSerializer.RegisterSerializer(
    new GuidSerializer(GuidRepresentation.Standard));

var mongoConventions = new ConventionPack
{
    // DistritoId se almacena como distritoId.
    new CamelCaseElementNameConvention(),

    // Los enums se guardan como texto.
    new EnumRepresentationConvention(BsonType.String),

    // Ignora campos adicionales como el _id automático.
    new IgnoreExtraElementsConvention(true)
};

ConventionRegistry.Register(
    "CentralEmergenciasApiConventions",
    mongoConventions,
    _ => true);

// =========================================================
// SERVICIOS DE ASP.NET CORE
// =========================================================

builder.Services.AddControllers();

builder.Services.AddOpenApi();

builder.Services.AddAuthorization();

// =========================================================
// KAFKA
// =========================================================

builder.Services.Configure<KafkaOptions>(
    builder.Configuration.GetSection(
        KafkaOptions.SectionName));

builder.Services.AddSingleton<
    IKafkaProducer,
    KafkaProducer>();

// =========================================================
// GENERADOR DE EMERGENCIAS
// =========================================================

builder.Services.AddSingleton<
    IGeneradorEmergencias,
    GeneradorEmergencias>();

// =========================================================
// BALANCE DE CARGA
// =========================================================

builder.Services.AddScoped<
    IBalanceService,
    BalanceService>();

// =========================================================
// MONGODB
// =========================================================

builder.Services.Configure<MongoOptions>(
    builder.Configuration.GetSection(
        MongoOptions.SectionName));

builder.Services.AddSingleton<MongoReadContext>();

// =========================================================
// CONSTRUIR APLICACIÓN
// =========================================================

var app = builder.Build();

// =========================================================
// INICIALIZAR DISTRITOS
// =========================================================

using (var scope = app.Services.CreateScope())
{
    var mongoContext =
        scope.ServiceProvider.GetRequiredService<MongoReadContext>();

    await mongoContext.InicializarDistritosAsync();
}

// =========================================================
// PIPELINE HTTP
// =========================================================

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

await app.RunAsync();