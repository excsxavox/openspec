using Microsoft.OpenApi.Models;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Infraestructura.Autenticacion;
using SaludSa.Compartido.Infraestructura.Autorizacion;
using SaludSa.Menu.Api.Grpc;
using SaludSa.Menu.Core.Aplicacion;
using SaludSa.Menu.Infraestructura;
using PermisosServicioGrpc = SaludSa.Menu.Api.Grpc.PermisosServicioGrpc;

var builder = WebApplication.CreateBuilder(args);

// ============================================
// CONFIGURACIÓN COMPARTIDA + KEY VAULT
// ============================================
builder.ConfigurarConfiguracionCompartida();
builder.Services.ConfigurarKeyVault(builder.Configuration);

// ============================================
// SERVICIOS
// ============================================
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddGrpc();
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

// ============================================
// CAPAS DE LA APLICACIÓN
// ============================================
builder.Services.AgregarInfraestructuraCompartida(builder.Configuration);
builder.Services.AgregarInfraestructuraMenu(builder.Configuration);
builder.Services.AgregarAplicacionMenu();

// ============================================
// LOGGING, AUTENTICACIÓN Y CORS
// ============================================
builder.Services.ConfigurarLoggingEventGrid(builder.Configuration, "SaludSa.Menu.Api");

// Autenticación JWT
builder.Services.AgregarAutenticacionJwt(builder.Configuration);

// Configurar autorización de permisos (middleware)
builder.Services.ConfigurarAutorizacionPermisos(builder.Configuration);

builder.Services.ConfigurarCorsDesdeConfiguracion(builder.Configuration, "AllowAngular", "Cors");

var app = builder.Build();

// ============================================
// PIPELINE HTTP
// ============================================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "API Menu SaludSa v1");
        options.RoutePrefix = string.Empty;
    });
}

app.UseCors("AllowAngular");

app.UseRouting();

// Middleware de autenticación JWT (valida token en cada petición)
app.UseAutenticacionJwt();

// Middleware de autorización de permisos
app.UseAutorizacionPermisos();

app.UseAuthorization();
app.MapGrpcService<MenuServicioGrpc>();
app.MapGrpcService<PermisosServicioGrpc>();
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

