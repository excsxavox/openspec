using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using SaludSa.ConexionExterna.Api.Config;
using SaludSa.ConexionExterna.Core;
using SaludSa.ConexionExterna.Core.Aplicacion.Config;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.ConexionExterna.Infraestructura;

var builder = WebApplication.CreateBuilder(args);

// Configuración compartida (shared-settings, KeyVault si está configurado)
builder.ConfigurarConfiguracionCompartida();

// Logging con Event Grid (registra ILoggerPort requerido por KeyVault)
builder.Services.ConfigurarLoggingEventGrid(builder.Configuration, "SaludSa.ConexionExterna.Api");
builder.Services.ConfigurarKeyVault(builder.Configuration);

// Configurar cliente de Affinity (requerido para endpoints específicos de Affinity)
builder.Services.AgregarAffinityCliente(builder.Configuration);

// Configurar opciones de CustomerSupport desde Key Vault (cancelaciones, productos requerimiento)
builder.Services.AgregarCustomerSupportCliente(builder.Configuration);

// Configurar opciones Servialamode desde Key Vault solo para nombre archivo digitalización (KeyVault:ServialamodeBaseUrlSecret)
builder.Services.AddSingleton<IConfigureOptions<ServialamodeClienteOptions>>(sp =>
    new ConfigureServialamodeClienteOptions(sp.GetRequiredService<SaludSa.Compartido.Logging.KeyVault.IServicioKeyVault>(), builder.Configuration));
builder.Services.Configure<ServialamodeClienteOptions>(_ => { });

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


builder.Services.AgregarNucleoConexionExterna();
builder.Services.AgregarInfraestructuraConexionExterna();

// Configurar opciones del Motor de Reglas (BaseUrl vacía = cálculo local POC)
builder.Services.Configure<SaludSa.ConexionExterna.Core.Aplicacion.Config.MotorReglasClienteOptions>(
    builder.Configuration.GetSection("MotorReglas"));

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
app.MapGrpcService<SaludSa.ConexionExterna.Api.Grpc.MotorReglasServicioGrpc>();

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
