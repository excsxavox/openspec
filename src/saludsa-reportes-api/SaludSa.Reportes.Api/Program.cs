using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.OpenApi.Models;
using Reportes.Aplicacion;
using Reportes.Aplicacion.Contratos;
using Reportes.Infraestructura;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Infraestructura.Autenticacion;
using SaludSa.Compartido.Logging.Abstractions;

Console.WriteLine("[Reportes] 1. Iniciando...");
Console.Out.Flush();

var builder = WebApplication.CreateBuilder(args);
Console.WriteLine("[Reportes] 2. CreateBuilder OK.");
Console.Out.Flush();

// ============================================
// CONFIGURACIÓN COMPARTIDA + KEY VAULT (igual que Autenticación)
// ============================================
builder.ConfigurarConfiguracionCompartida();
Console.WriteLine("[Reportes] 3. ConfigurarConfiguracionCompartida OK.");
Console.Out.Flush();

builder.Services.ConfigurarKeyVault(builder.Configuration);
Console.WriteLine("[Reportes] 4. ConfigurarKeyVault OK.");
Console.Out.Flush();

// Agregar servicios al contenedor
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // IMPORTANTE: Agregar converters personalizados ANTES del JsonStringEnumConverter
        // para que tengan prioridad en la deserialización
        options.JsonSerializerOptions.Converters.Add(new TipoReporteAlertasJsonConverter());
        // Configurar serialización de enums como strings para otros enums
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        // Permitir nombres de propiedades en camelCase
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    });


builder.Services.AddSignalR();
Console.WriteLine("[Reportes] 5. AddControllers+SignalR OK.");
Console.Out.Flush();

builder.Services.AgregarFabricConnection(builder.Configuration, "Fabric");
Console.WriteLine("[Reportes] 6. Fabric OK.");
Console.Out.Flush();

builder.Services.AgregarAplicacion();
builder.Services.AgregarInfraestructura();
Console.WriteLine("[Reportes] 7. Aplicacion+Infra OK.");
Console.Out.Flush();

try
{
    builder.Services.ConfigurarLoggingEventGrid(builder.Configuration, "SaludSa.Reportes.Api");
    Console.WriteLine("[Reportes] 8. EventGrid OK.");
}
catch (Exception exEventGrid)
{
    Console.WriteLine("[Reportes] EventGrid no disponible, arrancando sin logging a Event Grid: " + exEventGrid.Message);
    try
    {
        var ruta = Path.Combine(Path.GetTempPath(), "reportes-api-arranque-error.txt");
        var msg = $"{exEventGrid.Message}\n{exEventGrid.StackTrace}";
        if (exEventGrid.InnerException != null)
            msg += $"\nInner: {exEventGrid.InnerException.Message}";
        File.WriteAllText(ruta, msg);
    }
    catch { }
    builder.Services.AddSingleton<ILoggerPort, LoggerPortNoOp>();
    builder.Services.AddScoped<IAuditoriaPort, AuditoriaPortNoOp>();
}
Console.Out.Flush();

builder.Services.AgregarClienteGrpcPerfil(builder.Configuration);
Console.WriteLine("[Reportes] 9. gRPC Perfil OK.");
Console.Out.Flush();

if (!string.IsNullOrWhiteSpace(builder.Configuration["gRPC:UsuariosUrl"]))
    builder.Services.AgregarClienteGrpcUsuarios(builder.Configuration);
else
    builder.Services.AddScoped<IUsuariosGrpcClient, UsuariosGrpcClientStub>();
Console.WriteLine("[Reportes] 10. gRPC Usuarios OK.");
Console.Out.Flush();

builder.Services.AgregarAutenticacionJwt(builder.Configuration);
Console.WriteLine("[Reportes] 11. JWT OK.");
Console.Out.Flush();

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

void EscribirErrorArranque(Exception ex, string fase)
{
    var msg = $"[Reportes] ERROR en {fase}: {ex.Message}\n{ex.StackTrace}";
    if (ex.InnerException != null)
        msg += $"\nInner: {ex.InnerException.Message}\n{ex.InnerException.StackTrace}";
    Console.Error.WriteLine(msg);
    try
    {
        var rutaError = Path.Combine(Path.GetTempPath(), "reportes-api-arranque-error.txt");
        File.WriteAllText(rutaError, msg);
        Console.Error.WriteLine("[Reportes] Error guardado en: " + rutaError);
    }
    catch { /* ignorar fallo al escribir archivo */ }
    Console.Out.Flush();
    Console.Error.Flush();
}

WebApplication app;
Console.WriteLine("[Reportes] Antes de builder.Build()...");
Console.Out.Flush();
try
{
    app = builder.Build();
    Console.WriteLine("[Reportes] builder.Build() OK.");
    Console.Out.Flush();
}
catch (Exception ex)
{
    EscribirErrorArranque(ex, "Build()");
    throw;
}

try
{
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "API Reportes SaludSa v1");
            options.RoutePrefix = string.Empty;
        });
    }

    app.UseRouting();
    app.UseCors("PermitirTodo");
    app.UseAutenticacionJwt();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();
    app.MapGet("/", () => Results.Ok(new
    {
        Mensaje = "API de Reportes SaludSa",
        Version = "1.0.0",
        Documentacion = "/swagger",
        Timestamp = DateTime.Now
    })).WithName("Root").WithTags("Info").ExcludeFromDescription();

    app.MapHub<Reportes.Infraestructura.Servicios.ExportJobHub>("/hubs/exports");

    app.MapGet("/api/reportes/salud", () => Results.Ok(new
    {
        Estado = "Saludable",
        Servicio = "SaludSa.Reportes.Api",
        Timestamp = DateTime.Now
    })).WithName("HealthCheck").WithTags("Info").ExcludeFromDescription();
}
catch (Exception ex)
{
    EscribirErrorArranque(ex, "Configuración del pipeline");
    throw;
}

Console.WriteLine("[Reportes] Iniciando servidor en http://localhost:5002 ...");
Console.Out.Flush();

try
{
    await app.RunAsync();
}
catch (Exception ex)
{
    EscribirErrorArranque(ex, "RunAsync()");
    throw;
}
