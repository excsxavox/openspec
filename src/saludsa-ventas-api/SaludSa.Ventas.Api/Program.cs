using System.Text.Json.Serialization;
using SaludSa.Ventas.Nucleo;
using SaludSa.Ventas.Infraestructura;
using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Infraestructura;
using SaludSa.Ventas.Nucleo;

var builder = WebApplication.CreateBuilder(args);

// ============================================
// CONFIGURACIÓN COMPARTIDA + KEY VAULT
// ============================================
builder.Configuration.AddJsonFile(
    Path.Combine(builder.Environment.ContentRootPath, "..", "..", "SaludSa.Compartido", "shared-settings.json"),
    optional: true,
    reloadOnChange: true);
builder.Configuration.AddKeyVaultIfConfigured();

// ============================================
// REGISTRAR SERVICIO DE KEY VAULT
// ============================================
builder.Services.AddMemoryCache();
builder.Services.Configure<OpcionesKeyVault>(
    builder.Configuration.GetSection("KeyVault"));
    
// PostConfigure para mapear VaultUri a UrlKeyVault si es necesario (compatibilidad con shared-settings.json)
builder.Services.PostConfigure<OpcionesKeyVault>(options =>
{
    if (string.IsNullOrEmpty(options.UrlKeyVault))
    {
        options.UrlKeyVault = builder.Configuration["KeyVault:VaultUri"] ?? string.Empty;
    }
});

builder.Services.AddSingleton<IServicioKeyVault, ServicioKeyVault>();

// Configurar servicios
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo 
    { 
        Title = "SaludSa Ventas API", 
        Version = "v1",
        Description = "API para gestión de ventas, certificados y digitalización"
    });
    
    // Incluir comentarios XML si están disponibles
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
    }
    
    // Ignorar errores al generar el schema
    c.IgnoreObsoleteActions();
    c.IgnoreObsoleteProperties();
    
    // Configurar para manejar errores de schema
    c.CustomSchemaIds(type => type.FullName?.Replace("+", "."));
});

//Configuracion Base de Datos
//builder.Services.AddDbContext<VentasDbContext>(options =>
//    options.UseSqlServer(
//        builder.Configuration.GetConnectionString("VentasDb"),
//        sqlOptions =>
//        {
//            sqlOptions.EnableRetryOnFailure(
//                maxRetryCount: 5,
//                maxRetryDelay: TimeSpan.FromSeconds(30),
//                errorNumbersToAdd: null);
//        }));


// Capas de la aplicación
builder.Services.AgregarInfraestructuraCompartida(builder.Configuration);
builder.Services.AgregarNucleoVentas();
builder.Services.AgregarInfraestructuraVentas(builder.Configuration);

// Logging y Auditoría con Event Grid
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Ventas.Api";
builder.Services.AgregarLoggingEventGrid(builder.Configuration, servicioOrigen);

// CORS (para desarrollo)
builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirTodo", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configuracion ya validada en InyeccionDependencias.cs al construir los servicios
var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("Aplicacion iniciada correctamente. Todas las configuraciones validadas.");

// Configurar pipeline HTTP
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("PermitirTodo");

// Solo redirigir a HTTPS en producción
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthorization();
app.MapControllers();

app.Run();
