using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Infraestructura;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Catalogos.Api.Grpc;
using SaludSa.Catalogos.Api.Servicios;

var builder = WebApplication.CreateBuilder(args);

// ============================================
// CONFIGURACIÓN COMPARTIDA + KEY VAULT
// ============================================
builder.Configuration.AddJsonFile(
    Path.Combine(builder.Environment.ContentRootPath, "..", "..", "SaludSa.Compartido", "shared-settings.json"),
    optional: true,
    reloadOnChange: true);
builder.Configuration.AddKeyVaultIfConfigured();

// Configurar servicios
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "SaludSa Catálogos API", Version = "v1" });
});

// Configurar opciones de caché
builder.Services.Configure<CacheOptions>(
    builder.Configuration.GetSection(CacheOptions.SectionName));

// Configurar opciones de precarga automática
builder.Services.Configure<PrecargaOptions>(
    builder.Configuration.GetSection(PrecargaOptions.SectionName));

// Capas de la aplicación
builder.Services.AgregarInfraestructuraCompartida(builder.Configuration);
builder.Services.AgregarNucleoCatalogos();
builder.Services.AgregarInfraestructuraCatalogos(builder.Configuration);

// Logging y Auditoría con Event Grid
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Catalogos.Api";
builder.Services.AgregarLoggingEventGrid(builder.Configuration, servicioOrigen);

// gRPC
builder.Services.AddGrpc();
builder.Services.AddGrpcReflection();

// Servicio de precarga automática en background
builder.Services.AddHostedService<PrecargaCatalogosHostedService>();

// CORS (para desarrollo y gRPC)
builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirTodo", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader()
              .WithExposedHeaders("Grpc-Status", "Grpc-Message", "Grpc-Encoding", "Grpc-Accept-Encoding");
    });
});

var app = builder.Build();

// ============================================
// VALIDAR CONFIGURACION CRITICA
// ============================================
var cacheOptions = app.Services.GetRequiredService<IOptions<CacheOptions>>().Value;
var precargaOptions = app.Services.GetRequiredService<IOptions<PrecargaOptions>>().Value;

// Validar Cache
if (!cacheOptions.ExpiracionCatalogosHoras.HasValue || cacheOptions.ExpiracionCatalogosHoras.Value <= 0)
{
    throw new InvalidOperationException(
        "Cache:ExpiracionCatalogosHoras no esta configurado o es invalido. " +
        "Verifica la seccion 'Cache' en appsettings.json o Key Vault");
}

if (!cacheOptions.ExpiracionPlanesHoras.HasValue || cacheOptions.ExpiracionPlanesHoras.Value <= 0)
{
    throw new InvalidOperationException(
        "Cache:ExpiracionPlanesHoras no esta configurado o es invalido. " +
        "Verifica la seccion 'Cache' en appsettings.json o Key Vault");
}

// Validar Precarga
if (!precargaOptions.HabilitarPrecargaAutomatica.HasValue)
{
    throw new InvalidOperationException(
        "Precarga:HabilitarPrecargaAutomatica no esta configurado. " +
        "Verifica la seccion 'Precarga' en appsettings.json o Key Vault");
}

if (!precargaOptions.DelayInicialSegundos.HasValue || precargaOptions.DelayInicialSegundos.Value < 0)
{
    throw new InvalidOperationException(
        "Precarga:DelayInicialSegundos no esta configurado o es invalido. " +
        "Verifica la seccion 'Precarga' en appsettings.json o Key Vault");
}

if (!precargaOptions.IntervaloRenovacionHoras.HasValue || precargaOptions.IntervaloRenovacionHoras.Value <= 0)
{
    throw new InvalidOperationException(
        "Precarga:IntervaloRenovacionHoras no esta configurado o es invalido. " +
        "Verifica la seccion 'Precarga' en appsettings.json o Key Vault");
}

if (!precargaOptions.LimpiarCacheAntesDePrecarga.HasValue)
{
    throw new InvalidOperationException(
        "Precarga:LimpiarCacheAntesDePrecarga no esta configurado. " +
        "Verifica la seccion 'Precarga' en appsettings.json o Key Vault");
}

// Log de confirmacion
var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation(
    "Configuracion de cache validada - Catalogos: {CatalogosHoras}h, Planes: {PlanesHoras}h",
    cacheOptions.ExpiracionCatalogosHoras.Value,
    cacheOptions.ExpiracionPlanesHoras.Value);

logger.LogInformation(
    "Configuracion de precarga validada - Habilitada: {Habilitada}, Delay: {Delay}s, Intervalo: {Intervalo}h, LimpiarCache: {Limpiar}",
    precargaOptions.HabilitarPrecargaAutomatica.Value,
    precargaOptions.DelayInicialSegundos.Value,
    precargaOptions.IntervaloRenovacionHoras.Value,
    precargaOptions.LimpiarCacheAntesDePrecarga.Value);

// Configurar pipeline HTTP
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapGrpcReflectionService(); // Para testing con grpcurl/grpcui
}

app.UseCors("PermitirTodo");
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Mapear servicio gRPC
app.MapGrpcService<CatalogosServicioGrpc>();

app.Run();


