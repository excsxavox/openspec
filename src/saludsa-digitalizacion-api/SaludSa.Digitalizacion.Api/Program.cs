using Microsoft.OpenApi.Models;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Infraestructura.Autenticacion;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Digitalizacion.Api.Grpc;
using SaludSa.Digitalizacion.Core.Aplicacion;
using SaludSa.Digitalizacion.Infraestructura;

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
builder.Services.AddSingleton<IServicioKeyVault, ServicioKeyVault>();

// ============================================
// AUTENTICACIÓN JWT
// ============================================
builder.Services.AgregarAutenticacionJwt(builder.Configuration);

// ============================================
// SERVICIOS
// ============================================
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// gRPC
builder.Services.AddGrpc();

// Capas de la aplicación
builder.Services.AgregarInfraestructuraCompartida(builder.Configuration);
builder.Services.AgregarInfraestructuraDigitalizacion(builder.Configuration);
builder.Services.AgregarAplicacionDigitalizacion();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "API Digitalizacion - SaludSa",
        Version = "v1",
        Description = "API de digitalizacion para SaludSa"
    });

    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

// Logging y Auditoría con Event Grid
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Digitalizacion.Api";
builder.Services.AgregarLoggingEventGrid(builder.Configuration, servicioOrigen);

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

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "API Digitalizacion SaludSa v1");
        options.RoutePrefix = string.Empty;
    });
}

app.UseCors("PermitirTodo");
app.UseAuthentication();
app.UseAuthorization();

// Mapear servicio gRPC
app.MapGrpcService<DigitalizacionServicioGrpc>();

app.MapControllers();

app.MapGet("/", () => Results.Ok(new
{
    Mensaje = "API Digitalizacion SaludSa",
    Version = "1.0.0",
    Documentacion = "/swagger",
    GrpcEndpoint = "http://localhost:5005",
    Timestamp = DateTime.Now
}))
.WithName("Root")
.WithTags("Info")
.ExcludeFromDescription();

await app.RunAsync();
