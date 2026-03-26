using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Logging.EventGrid;
using SaludSa.Compartido.Infraestructura.Persistencia;
using SaludSa.Compartido.Infraestructura.Autenticacion;
using SaludSa.Compartido.Infraestructura.Autorizacion;
using SaludSa.Compartido.Infraestructura.Servicios;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Seguridad.Infraestructura;
using SaludSa.Seguridad.Infraestructura.DbContext;
using SaludSa.Seguridad.Infraestructura.Servicios;
using SaludSa.Seguridad.Nucleo;
using SaludSa.Seguridad.Api.Grpc;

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

// Configuración Base de Datos
builder.Services.AddDbContext<SeguridadDbContext>((sp, options) =>
{
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("SeguridadDb"),
        sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null);
        });

    var servicioOrigenSeguridad = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Seguridad.Api";
    var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
    options.AddInterceptors(new RellenarAuditoriaEntidadInterceptor(httpContextAccessor));
    var auditoria = sp.GetService<IAuditoriaPort>();
    if (auditoria != null)
    {
        options.AddInterceptors(new AuditoriaInterceptor(auditoria, httpContextAccessor, servicioOrigenSeguridad));
    }
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "SaludSa Seguridad API", Version = "v1" });
});

// gRPC
builder.Services.AddGrpc();
builder.Services.AddGrpcReflection();

// Capas de la aplicación
builder.Services.AgregarInfraestructuraCompartida(builder.Configuration);
builder.Services.AgregarNucleoSeguridad();
builder.Services.AgregarInfraestructuraSeguridad(builder.Configuration);

// Autenticación JWT (registra IServicioValidacionToken requerido por UseAutenticacionJwt)
builder.Services.AgregarAutenticacionJwt(builder.Configuration);

// Autorización de permisos (registra AutenticacionGrpcClient requerido por UseAutorizacionPermisos)
builder.Services.ConfigurarAutorizacionPermisos(builder.Configuration);

// Servicio de cifrado RSA
builder.Services.AgregarServicioCifradoRSA(builder.Configuration);

// Logging y Auditoría con Event Grid (DEBE ir ANTES de DataProtection porque ILoggerPort es requerido)
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Seguridad.Api";
builder.Services.AgregarLoggingEventGrid(builder.Configuration, servicioOrigen);

// Configurar ASP.NET Core Data Protection (requiere ILoggerPort ya registrado)
builder.Services.AgregarDataProtection(builder.Configuration);

// CORS - Configuración Segura
var origenesPermitidos = builder.Configuration.GetSection("Cors:OrigenesPermitidos").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy", policy =>
    {
        if (origenesPermitidos.Length > 0)
        {
            policy.WithOrigins(origenesPermitidos)
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .WithExposedHeaders("Grpc-Status", "Grpc-Message", "Grpc-Encoding", "Grpc-Accept-Encoding")
                  .AllowCredentials();
        }
        else if (builder.Environment.IsDevelopment())
        {
            // Solo en desarrollo sin configuración: advertir pero permitir localhost
            policy.SetIsOriginAllowed(origin => 
                {
                    var uri = new Uri(origin);
                    return uri.Host == "localhost" || uri.Host == "127.0.0.1";
                })
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .WithExposedHeaders("Grpc-Status", "Grpc-Message", "Grpc-Encoding", "Grpc-Accept-Encoding")
                  .AllowCredentials();
        }
        // En producción sin orígenes configurados: CORS bloqueado (comportamiento por defecto)
    });
});

var app = builder.Build();

// Validar configuración de Data Protection
var logger = app.Services.GetRequiredService<ILogger<Program>>();
var loggerEventGrid = app.Services.GetService<ILoggerPort>();
var environment = app.Services.GetRequiredService<IWebHostEnvironment>();
if (loggerEventGrid != null)
{
    DataProtectionService.ValidarConfiguracion(builder.Configuration, environment, loggerEventGrid);
}

logger.LogInformation("Aplicación iniciada correctamente. Todas las configuraciones validadas.");

// Configurar pipeline HTTP
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapGrpcReflectionService();
}

app.UseCors("CorsPolicy");

// Solo redirigir a HTTPS en producción
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseRouting();

// Middleware de autenticación JWT (valida token en cada petición)
app.UseAutenticacionJwt();

// Middleware de autorización de permisos
app.UseAutorizacionPermisos();

app.UseAuthorization();

// Mapear servicios gRPC (antes de MapControllers)
app.MapGrpcService<SeguridadServicioGrpc>();

app.MapControllers();

// Endpoint de salud para gRPC
app.MapGet("/", () => "Seguridad API con gRPC en puerto 5009. Use un cliente gRPC para conectarse.");

await app.RunAsync();