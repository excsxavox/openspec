using System.Text.Json;
using System.Text.Json.Serialization;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Logging.KeyVault;
using Reportes.Aplicacion;
using Reportes.Infraestructura;
using Microsoft.OpenApi.Models;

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

// Agregar servicios al contenedor
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Configurar serialización de enums como strings
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        // Permitir nombres de propiedades en camelCase
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    });


builder.Services.AddSignalR();
// Configurar conexión a Microsoft Fabric
builder.Services.AgregarFabricConnection(builder.Configuration, "Fabric");

// Registrar capas de la aplicación
builder.Services.AgregarAplicacion();
builder.Services.AgregarInfraestructura();

// Logging y Auditoría con Event Grid
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Reportes.Api";
builder.Services.AgregarLoggingEventGrid(builder.Configuration, servicioOrigen);

// Configurar Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "API de Reportes - SaludSa",
        Version = "v1",
        Description = "API para generación de reportes de ventas y reportes totales",
        Contact = new OpenApiContact
        {
            Name = "Equipo de Desarrollo SaludSa",
            Email = "desarrollo@saludsa.com"
        }
    });

    // Incluir comentarios XML si están disponibles
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

// Configurar CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirTodo", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://localhost:5173", "http://localhost:4200") // Agrega los orígenes de tu frontend
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();  // IMPORTANTE: SignalR requiere AllowCredentials
    });
});


// Configurar logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

var app = builder.Build();

// Configurar el pipeline de HTTP request
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "API Reportes SaludSa v1");
        options.RoutePrefix = string.Empty; // Swagger en la raíz
    });
}

app.UseRouting();

app.UseCors("PermitirTodo");

app.UseAuthorization();

app.MapControllers();

// Endpoint de bienvenida
app.MapGet("/", () => Results.Ok(new
{
    Mensaje = "API de Reportes SaludSa",
    Version = "1.0.0",
    Documentacion = "/swagger",
    Timestamp = DateTime.Now
}))
.WithName("Root")
.WithTags("Info")
.ExcludeFromDescription();

// Mapear SignalR Hub
app.MapHub<Reportes.Infraestructura.Servicios.ExportJobHub>("/hubs/exports");

// Health check endpoint
app.MapGet("/api/reportes/salud", () => Results.Ok(new
{
    Estado = "Saludable",
    Servicio = "SaludSa.Reportes.Api",
    Timestamp = DateTime.Now
}))
.WithName("HealthCheck")
.WithTags("Info")
.ExcludeFromDescription();

app.Run();
