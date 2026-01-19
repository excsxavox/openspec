using Microsoft.OpenApi.Models;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Menu.Api.Grpc;
using SaludSa.Menu.Core.Aplicacion;
using SaludSa.Menu.Infraestructura;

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
// SERVICIOS
// ============================================
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// gRPC
builder.Services.AddGrpc();

// Capas de la aplicación
builder.Services.AgregarInfraestructuraCompartida(builder.Configuration);
builder.Services.AgregarInfraestructuraMenu(builder.Configuration);
builder.Services.AgregarAplicacionMenu();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "API Menu - SaludSa",
        Version = "v1",
        Description = "API de menu para SaludSa"
    });

    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

// Logging y Auditoría con Event Grid
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Menu.Api";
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
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "API Menu SaludSa v1");
        options.RoutePrefix = string.Empty;
    });
}


app.UseCors("PermitirTodo");
app.UseAuthorization();

// Mapear servicio gRPC
app.MapGrpcService<MenuServicioGrpc>();

app.MapControllers();

app.MapGet("/", () => Results.Ok(new
{
    Mensaje = "API Menu SaludSa",
    Version = "1.0.0",
    Documentacion = "/swagger",
    GrpcEndpoint = "http://localhost:5004",
    Timestamp = DateTime.Now
}))
.WithName("Root")
.WithTags("Info")
.ExcludeFromDescription();

await app.RunAsync();
