using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Infraestructura;
using SaludSa.Compartido.Infraestructura;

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

// Capas de la aplicación
builder.Services.AgregarInfraestructuraCompartida(builder.Configuration);
builder.Services.AgregarNucleoCatalogos();
builder.Services.AgregarInfraestructuraCatalogos(builder.Configuration);

// Logging y Auditoría con Event Grid
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Catalogos.Api";
builder.Services.AgregarLoggingEventGrid(builder.Configuration, servicioOrigen);

// CORS (para desarrollo)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// ============================================
// VALIDAR CONFIGURACIÓN CRÍTICA
// ============================================
var cacheOptions = app.Services.GetRequiredService<IOptions<CacheOptions>>().Value;

if (!cacheOptions.ExpiracionCatalogosHoras.HasValue || cacheOptions.ExpiracionCatalogosHoras.Value <= 0)
{
    throw new InvalidOperationException(
        "Cache:ExpiracionCatalogosHoras no está configurado o es inválido. " +
        "Verifica la sección 'Cache' en appsettings.json");
}

if (!cacheOptions.ExpiracionPlanesHoras.HasValue || cacheOptions.ExpiracionPlanesHoras.Value <= 0)
{
    throw new InvalidOperationException(
        "Cache:ExpiracionPlanesHoras no está configurado o es inválido. " +
        "Verifica la sección 'Cache' en appsettings.json");
}

// Log de confirmación
var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation(
    "✅ Configuración de caché validada - Catálogos: {CatalogosHoras}h, Planes: {PlanesHoras}h",
    cacheOptions.ExpiracionCatalogosHoras.Value,
    cacheOptions.ExpiracionPlanesHoras.Value);

// Configurar pipeline HTTP
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();


