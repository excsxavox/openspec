using Microsoft.OpenApi.Models;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Infraestructura.Autenticacion;
using SaludSa.Compartido.Infraestructura.Autorizacion;
using SaludSa.Perfil.Core;
using SaludSa.Perfil.Infraestructura;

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
builder.Services.AddGrpcReflection();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "API Perfil - SaludSa",
        Version = "v1",
        Description = "API de perfil para SaludSa"
    });

    // Configurar autenticación JWT Bearer para Swagger
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header usando el esquema Bearer. Ejemplo: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });

    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

// ============================================
// LOGGING (DEBE ir ANTES de las capas para que ILoggerPort esté disponible)
// ============================================
builder.Services.ConfigurarLoggingEventGrid(builder.Configuration, "SaludSa.Perfil.Api");

// ============================================
// CAPAS DE LA APLICACIÓN
// ============================================
builder.Services.AgregarNucleoPerfil();
builder.Services.AgregarInfraestructuraPerfil(builder.Configuration);

// ============================================
// AUTENTICACIÓN Y CORS
// ============================================

builder.Services.AgregarAutenticacionJwt(builder.Configuration);
builder.Services.AgregarValidacionSesionGrpc(builder.Configuration);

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
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "API Perfil SaludSa v1");
        options.RoutePrefix = string.Empty;
    });
}

app.UseRouting();
app.UseCors("AllowAngular");
app.UseAutenticacionJwt();
app.UseAutorizacionPermisos();
app.UseAuthorization();
app.MapGrpcService<SaludSa.Perfil.Api.Grpc.PerfilServicioGrpc>();
app.MapControllers();

app.MapGet("/", () => Results.Ok(new
{
    Mensaje = "API Perfil SaludSa",
    Version = "1.0.0",
    Documentacion = "/swagger",
    Timestamp = DateTime.Now
}))
.WithName("Root")
.WithTags("Info")
.ExcludeFromDescription();

await app.RunAsync();

