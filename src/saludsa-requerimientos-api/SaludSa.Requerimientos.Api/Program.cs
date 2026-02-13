using Microsoft.OpenApi.Models;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Infraestructura.Autenticacion;
using SaludSa.Compartido.Infraestructura.Autorizacion;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Requerimientos.Core;
using SaludSa.Requerimientos.Infraestructura;

var builder = WebApplication.CreateBuilder(args);

// ============================================
// CONFIGURACIÓN COMPARTIDA + KEY VAULT

builder.Configuration.AddJsonFile(
    Path.Combine(builder.Environment.ContentRootPath, "..", "..", "SaludSa.Compartido", "shared-settings.json"),
    optional: true,
    reloadOnChange: true);
builder.Configuration.AddKeyVaultIfConfigured();

// Registrar Key Vault service
builder.Services.AddMemoryCache();

// Configurar OpcionesKeyVault y validar que UrlKeyVault esté presente
var keyVaultSection = builder.Configuration.GetSection("KeyVault");
var urlKeyVault = keyVaultSection["UrlKeyVault"];

if (!keyVaultSection.Exists() || string.IsNullOrWhiteSpace(urlKeyVault))
{
    var environment = builder.Environment.EnvironmentName;
    throw new InvalidOperationException(
        $"KeyVault:UrlKeyVault no está configurado. " +
        $"Entorno actual: {environment}. " +
        $"Verifique que appsettings.{environment}.json esté siendo cargado correctamente y que contenga la propiedad 'KeyVault:UrlKeyVault'.");
}

builder.Services.Configure<OpcionesKeyVault>(keyVaultSection);
builder.Services.AddSingleton<IServicioKeyVault, ServicioKeyVault>();

// ============================================
// SERVICIOS DE APLICACIÓN
// ============================================
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
    });
builder.Services.AddEndpointsApiExplorer();

// Registrar Core y Infraestructura
builder.Services.AgregarNucleoRequerimientos();
builder.Services.AgregarInfraestructuraRequerimientos(builder.Configuration);

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "API Requerimientos - SaludSa",
        Version = "v1",
        Description = "API de requerimientos (atención al cliente) para SaludSa"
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

// Logging y Auditoría con Event Grid
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Requerimientos.Api";
builder.Services.AgregarLoggingEventGrid(builder.Configuration, servicioOrigen);

// Autenticación JWT
builder.Services.AgregarAutenticacionJwt(builder.Configuration);

// Autorización de permisos (cliente gRPC a Autenticacion API para validar token + sesión + permisos por ruta)
builder.Services.ConfigurarAutorizacionPermisos(builder.Configuration);

// Validación de sesiones activas vía gRPC contra autenticacion-api
builder.Services.AgregarValidacionSesionGrpc(builder.Configuration);

// CORS: Configuración segura desde appsettings
builder.Services.ConfigurarCorsDesdeConfiguracion(builder.Configuration, "AllowRequerimientos", "Cors");

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "API Requerimientos SaludSa v1");
        options.RoutePrefix = string.Empty;
    });
}

app.UseRouting();

app.UseCors("AllowRequerimientos");

// Middleware de autenticación JWT (valida token en cada petición)
app.UseAutenticacionJwt();

// Middleware de autorización de permisos
app.UseAutorizacionPermisos();

app.UseAuthorization();

app.MapControllers();

app.MapGet("/", () => Results.Ok(new
{
    Mensaje = "API Requerimientos SaludSa",
    Version = "1.0.0",
    Documentacion = "/swagger",
    Timestamp = DateTime.Now
}))
.AllowAnonymous()
.WithName("Root")
.WithTags("Info")
.ExcludeFromDescription();

await app.RunAsync();
