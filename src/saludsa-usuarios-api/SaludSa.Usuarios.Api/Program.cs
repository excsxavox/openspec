using SaludSa.Usuarios.Api.Grpc;
using SaludSa.Usuarios.Nucleo;
using SaludSa.Usuarios.Infraestructura;
using SaludSa.Usuarios.Api.Infraestructura;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Infraestructura.Autenticacion;
using Microsoft.OpenApi.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authentication;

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
// CONFIGURACIÓN DE KESTREL PARA gRPC (HTTP/2)
// ============================================
if (builder.Environment.IsDevelopment())
{
    // Habilitar HTTP/2 sin TLS a nivel de aplicación (requerido para gRPC en desarrollo)
    AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);
    
    // Configurar Kestrel para permitir HTTP/2 sin TLS
    builder.WebHost.ConfigureKestrel(options =>
    {
        options.ConfigureEndpointDefaults(listenOptions =>
        {
            // Permitir HTTP/1 y HTTP/2 en el mismo endpoint
            listenOptions.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1AndHttp2;
        });
    });
}

// ============================================
// REGISTRAR SERVICIO DE KEY VAULT
// ============================================
builder.Services.AddMemoryCache();
builder.Services.Configure<SaludSa.Compartido.Logging.KeyVault.OpcionesKeyVault>(
    builder.Configuration.GetSection("KeyVault"));
builder.Services.AddSingleton<SaludSa.Compartido.Logging.KeyVault.IServicioKeyVault, 
    SaludSa.Compartido.Logging.KeyVault.ServicioKeyVault>();

// Configurar servicios
builder.Services.AddHttpContextAccessor();
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });
builder.Services.AddEndpointsApiExplorer();

// SignalR para notificaciones en tiempo real
builder.Services.AddSignalR();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SaludSa Usuarios API",
        Version = "v1",
        Description = "API de gestión de usuarios para SaludSa con soporte gRPC"
    });

    // Configurar autenticación JWT Bearer para Swagger
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header usando el esquema Bearer. Ejemplo: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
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
});

// gRPC
builder.Services.AddGrpc();
builder.Services.AddGrpcReflection();

// Capas de la aplicación
builder.Services.AgregarInfraestructuraCompartida(builder.Configuration);
builder.Services.AgregarNucleoUsuarios();
builder.Services.AgregarInfraestructuraUsuarios(builder.Configuration);

// Logging y Auditoría con Event Grid
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Usuarios.Api";
builder.Services.AgregarLoggingEventGrid(builder.Configuration, servicioOrigen);

// Autenticación JWT
builder.Services.AgregarAutenticacionJwt(builder.Configuration);

// Validación de sesiones activas vía gRPC contra autenticacion-api
builder.Services.AgregarValidacionSesionGrpc(builder.Configuration);

// En desarrollo, permitir todas las peticiones sin autenticación
if (builder.Environment.IsDevelopment())
{
    // Configurar autenticación por defecto que siempre tenga éxito en desarrollo
    builder.Services.AddAuthentication("Development")
        .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, DesarrolloAuthHandler>(
            "Development", options => { });
    
    // Configurar autorización para permitir todo en desarrollo
    builder.Services.AddAuthorization(options =>
    {
        options.DefaultPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder("Development")
            .RequireAssertion(_ => true)
            .Build();
    });
}

// CORS (para desarrollo y producción)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.WithOrigins(
                "http://localhost:3000", 
                "http://localhost:5173", 
                "http://localhost:4200",
                // Agregar aquí el dominio de tu frontend en producción
                "https://tu-dominio-frontend.com",
                "https://jolly-tree-0bab78d0f.4.azurestaticapps.net"
            )
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials() // IMPORTANTE: SignalR requiere AllowCredentials
              .WithExposedHeaders("Grpc-Status", "Grpc-Message", "Grpc-Encoding", "Grpc-Accept-Encoding");
    });
});
var app = builder.Build();

// Configurar pipeline HTTP
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Usuarios API v1");
        c.RoutePrefix = string.Empty; // Swagger en la raíz
    });
    app.MapGrpcReflectionService();
}

app.UseCors("AllowAll");

app.MapHub<SaludSa.Usuarios.Infraestructura.Servicios.BulkLoadJobHub>("/hubs/bulk-load");

// Middleware de autenticación JWT (valida token en cada petición)
// Desactivado temporalmente en desarrollo
if (!app.Environment.IsDevelopment())
{
    app.UseAutenticacionJwt();
}

// Middleware de autenticación de ASP.NET Core (requerido para [Authorize])
app.UseAuthentication();

app.UseAuthorization();

// IMPORTANTE: Mapear servicios gRPC ANTES de MapControllers para evitar conflictos
// gRPC necesita estar en el pipeline antes de los controladores REST
app.MapGrpcService<UsuariosServicioGrpc>();

app.MapControllers();

// Endpoint de salud para gRPC
app.MapGet("/", () => "Usuarios API con gRPC en puerto 5012. Use un cliente gRPC para conectarse.");

await app.RunAsync();