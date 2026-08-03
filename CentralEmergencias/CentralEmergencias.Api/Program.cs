using CentralEmergencias.Api.Configuration;
using CentralEmergencias.Api.Data;
using CentralEmergencias.Api.Kafka;
using CentralEmergencias.Api.Services;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;

var builder = WebApplication.CreateBuilder(args);

// =========================================================
// CONFIGURACIÓN DE SERIALIZACIÓN DE MONGODB
// =========================================================

BsonSerializer.RegisterSerializer(
    new GuidSerializer(GuidRepresentation.Standard));

var mongoConventions = new ConventionPack
{

    new CamelCaseElementNameConvention(),

    new EnumRepresentationConvention(
        BsonType.String),

    // MongoDB crea automáticamente el campo _id.
    // Esta convención permite ignorarlo si no está
    // declarado dentro de nuestros modelos.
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

// Permite exponer el endpoint /health.
builder.Services.AddHealthChecks();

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
// REGITRO SERVICIO
// =========================================================

builder.Services.AddScoped<
    IEmergenciasConsultaService,
    EmergenciasConsultaService>(); 

// =========================================================
// MONGODB
// =========================================================

builder.Services.Configure<MongoOptions>(
    builder.Configuration.GetSection(
        MongoOptions.SectionName));

builder.Services.AddSingleton<MongoReadContext>();

// =========================================================
// CONSTRUIR LA APLICACIÓN
// =========================================================

var app = builder.Build();

// =========================================================
// INICIALIZAR DISTRITOS
// =========================================================

// En ejecución local se inicializan normalmente.
//
// Cuando tengamos dos APIs en Docker, solamente API 1
// tendrá habilitada esta opción para evitar que ambas
// intenten insertar los distritos simultáneamente.
var inicializarDistritos =
    builder.Configuration.GetValue(
        "InicializarDistritos",
        true);

if (inicializarDistritos)
{
    using var scope = app.Services.CreateScope();

    var mongoContext =
        scope.ServiceProvider
            .GetRequiredService<MongoReadContext>();

    await mongoContext.InicializarDistritosAsync();
}

// =========================================================
// PIPELINE HTTP
// =========================================================

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// En Docker utilizaremos HTTP internamente.
// NGINX será el punto de entrada del sistema.
if (!app.Environment.IsEnvironment("Docker"))
{
    app.UseHttpsRedirection();
}

app.UseAuthorization();

app.MapControllers();

// =========================================================
// HEALTH CHECK
// GET /health
// =========================================================

app.MapHealthChecks(
    "/health",
    new HealthCheckOptions
    {
        AllowCachingResponses = false
    });

// =========================================================
// IDENTIFICAR LA INSTANCIA
// GET /api/sistema/instancia
// =========================================================

// Este endpoint permitirá comprobar visualmente si NGINX
// envió la petición a API 1 o API 2.
app.MapGet(
    "/api/sistema/instancia",
    (IHostEnvironment environment) =>
    {
        var nombreInstancia =
            Environment.GetEnvironmentVariable(
                "INSTANCE_NAME")
            ?? Environment.MachineName;

        return Results.Ok(new
        {
            estado = "Disponible",

            instancia = nombreInstancia,

            maquina = Environment.MachineName,

            ambiente = environment.EnvironmentName,

            fechaHoraUtc = DateTime.UtcNow
        });
    });

await app.RunAsync();