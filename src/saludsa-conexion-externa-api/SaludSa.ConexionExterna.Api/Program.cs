using Microsoft.OpenApi.Models;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.ConexionExterna.Core;
using SaludSa.ConexionExterna.Infraestructura;

var builder = WebApplication.CreateBuilder(args);

// Habilitar HTTP/2 sin TLS a nivel de aplicación (requerido para gRPC en desarrollo)
AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);

// Configurar Kestrel para permitir HTTP/1 y HTTP/2 (requerido para gRPC)
builder.WebHost.ConfigureKestrel(options =>
{
    options.ConfigureEndpointDefaults(listenOptions =>
    {
        // Permitir HTTP/1 y HTTP/2 en el mismo endpoint (requerido para gRPC)
        listenOptions.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1AndHttp2;
    });
});

// Configuración compartida (shared-settings, KeyVault si está configurado)
builder.ConfigurarConfiguracionCompartida();

// Logging con Event Grid (registra ILoggerPort requerido por KeyVault)
builder.Services.ConfigurarLoggingEventGrid(builder.Configuration, "SaludSa.ConexionExterna.Api");
builder.Services.ConfigurarKeyVault(builder.Configuration);

// Configurar cliente de Affinity (requerido para endpoints específicos de Affinity)
builder.Services.AgregarAffinityCliente(builder.Configuration);

// Configurar opciones de CustomerSupport desde Key Vault (CustomerSupport--BaseUrl)
builder.Services.AgregarCustomerSupportCliente(builder.Configuration);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "API Conexión Externa - SaludSa",
        Version = "v1",
        Description = "Proxy genérico para llamar a endpoints externos. Envía la solicitud al URL indicado y devuelve la respuesta sin modificar."
    });

    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirTodo", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://localhost:5173", "http://localhost:4200")
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AgregarNucleoConexionExterna();
builder.Services.AgregarInfraestructuraConexionExterna();

// gRPC
builder.Services.AddGrpc();
builder.Services.AddGrpcReflection();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "API Conexión Externa SaludSa v1");
        options.RoutePrefix = string.Empty;
    });
}

app.UseRouting();
app.UseCors("PermitirTodo");

// Mapear servicios gRPC (antes de MapControllers)
app.MapGrpcService<SaludSa.ConexionExterna.Api.Grpc.ConexionExternaServicioGrpc>();

if (app.Environment.IsDevelopment())
{
    app.MapGrpcReflectionService();
}

app.MapControllers();

app.MapGet("/", () => Results.Ok(new
{
    Mensaje = "API Conexión Externa SaludSa",
    Version = "1.0.0",
    Documentacion = "/swagger",
    Endpoint = "POST /api/conexion-externa/v1/llamar",
    Timestamp = DateTime.Now
}))
.WithName("Root")
.WithTags("Info")
.ExcludeFromDescription();

await app.RunAsync();
