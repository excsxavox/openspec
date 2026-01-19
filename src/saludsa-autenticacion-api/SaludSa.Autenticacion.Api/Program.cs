using SaludSa.Autenticacion.Core;
using SaludSa.Autenticacion.Infraestructura;
using SaludSa.Autenticacion.Api.Middleware;
using SaludSa.Autenticacion.Api.Servicios;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Infraestructura.Autenticacion;
using SaludSa.Compartido.Logging.KeyVault;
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

// Configuración de Key Vault para IServicioKeyVault
builder.Services.AddMemoryCache();
builder.Services.Configure<OpcionesKeyVault>(
    builder.Configuration.GetSection("KeyVault"));
builder.Services.AddSingleton<IServicioKeyVault, ServicioKeyVault>();

// Servicios
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddGrpc(); // Agregar servicios gRPC
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SaludSa Autenticación API",
        Version = "v1",
        Description = "API principal de autenticación para SaludSa"
    });
});

// Capas de la aplicación
builder.Services.AgregarInfraestructuraCompartida(builder.Configuration);
builder.Services.AgregarNucleoAutenticacion();
builder.Services.AgregarInfraestructuraAutenticacion(builder.Configuration);

// Logging y Auditoría con Event Grid
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Autenticacion.Api";
builder.Services.AgregarLoggingEventGrid(builder.Configuration, servicioOrigen);

// Autenticación JWT con validación de sesiones activas
// El microservicio de autenticación valida sesiones en BD (ServicioValidacionSesion registrado en Infraestructura)
builder.Services.AgregarAutenticacionJwt(builder.Configuration, validarSesionesActivas: true);

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
    {
        var origenes = builder.Configuration.GetSection("Cors:OrigenesPermitidos").Get<string[]>()
            ?? new[] { "http://localhost:4200" };

        policy.WithOrigins(origenes)
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// Health checks
builder.Services.AddHealthChecks()
    .AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy());

var app = builder.Build();

// Pipeline HTTP
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Autenticación API v1");
        c.RoutePrefix = string.Empty; // Swagger en la raíz
    });
}

app.UseCors("AllowAngular");

// Middleware de autenticación JWT (valida token en cada petición)
app.UseAutenticacionJwt();

// Middleware de seguridad para tokens encriptados
app.UseSeguridadTokenEncriptado();

app.UseAuthorization();
app.MapControllers();
app.MapGrpcService<AutenticacionGrpcServicio>(); // Mapear servicio gRPC
app.MapHealthChecks("/health");

app.Logger.LogInformation("🚀 Autenticación API iniciada. Endpoints disponibles:");
app.Logger.LogInformation("   - POST /api/v1/autenticacion/validar-correo");
app.Logger.LogInformation("   - GET /health");

await app.RunAsync();
