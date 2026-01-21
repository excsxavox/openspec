using SaludSa.Autenticacion.Core;
using SaludSa.Autenticacion.Infraestructura;
using SaludSa.Autenticacion.Api.Middleware;
using SaludSa.Autenticacion.Api.Servicios;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Infraestructura.Autenticacion;
using Microsoft.OpenApi.Models;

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
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SaludSa Autenticación API",
        Version = "v1",
        Description = "API principal de autenticación para SaludSa"
    });
});

// ============================================
// CAPAS DE LA APLICACIÓN
// ============================================
builder.Services.AgregarInfraestructuraCompartida(builder.Configuration);
builder.Services.AgregarNucleoAutenticacion();
builder.Services.AgregarInfraestructuraAutenticacion(builder.Configuration);

// ============================================
// LOGGING, AUTENTICACIÓN Y CORS
// ============================================
builder.Services.ConfigurarLoggingEventGrid(builder.Configuration, "SaludSa.Autenticacion.Api");

// El microservicio de autenticación valida sesiones en BD
builder.Services.AgregarAutenticacionJwt(builder.Configuration, validarSesionesActivas: true);

builder.Services.ConfigurarCorsDesdeConfiguracion(builder.Configuration, "AllowAngular", "Cors");

builder.Services.ConfigurarHealthChecks();

var app = builder.Build();

// ============================================
// PIPELINE HTTP
// ============================================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Autenticación API v1");
        c.RoutePrefix = string.Empty;
    });
}

app.UseCors("AllowAngular");
app.UseAutenticacionJwt();
app.UseSeguridadTokenEncriptado();
app.UseAuthorization();
app.MapControllers();
app.MapGrpcService<AutenticacionGrpcServicio>();
app.MapHealthChecks("/health");

app.Logger.LogInformation("🚀 Autenticación API iniciada. Endpoints: POST /api/v1/autenticacion/validar-correo, GET /health");

await app.RunAsync();

