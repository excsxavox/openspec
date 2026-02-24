using Grpc.AspNetCore.Web;
using SaludSa.Usuarios.Api.Grpc;
using SaludSa.Usuarios.Nucleo;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Infraestructura;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Infraestructura.Autenticacion;
using SaludSa.Compartido.Infraestructura.Autorizacion;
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
// Solo en desarrollo local: habilitar HTTP/2 sin TLS (no afecta al entorno desplegado)
if (builder.Environment.IsDevelopment())
{
    AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);
}

// Configurar Kestrel para permitir HTTP/1 y HTTP/2 (siempre, no solo en desarrollo)
// Esto es necesario para que gRPC funcione correctamente
builder.WebHost.ConfigureKestrel(options =>
{
    // Configurar todos los endpoints por defecto para aceptar HTTP/1 y HTTP/2
    // Esto aplica a todos los endpoints configurados en launchSettings.json o appsettings.json
    options.ConfigureEndpointDefaults(listenOptions =>
    {
        // Permitir HTTP/1 y HTTP/2 en el mismo endpoint (requerido para gRPC)
        listenOptions.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1AndHttp2;
    });
});

// ============================================
// REGISTRAR SERVICIO DE KEY VAULT
// ============================================
builder.Services.AddMemoryCache();
builder.Services.Configure<SaludSa.Compartido.Logging.KeyVault.OpcionesKeyVault>(
    builder.Configuration.GetSection("KeyVault"));
    
// PostConfigure para mapear VaultUri a UrlKeyVault si es necesario (compatibilidad con shared-settings.json)
builder.Services.PostConfigure<SaludSa.Compartido.Logging.KeyVault.OpcionesKeyVault>(options =>
{
    if (string.IsNullOrEmpty(options.UrlKeyVault))
    {
        options.UrlKeyVault = builder.Configuration["KeyVault:VaultUri"] ?? string.Empty;
    }
});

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

// gRPC y gRPC-Web (permite clientes que usan HTTP/1.1 cuando el servidor rechaza HTTP/2)
builder.Services.AddGrpc();
builder.Services.AddGrpcReflection();
builder.Services.AddScoped<DependenciasLugarYZonaGrpc>(sp => new DependenciasLugarYZonaGrpc(
    sp.GetRequiredService<IObtenerLugarPorIdCasoDeUso>(),
    sp.GetRequiredService<IObtenerLugarPorIdAffinityCasoDeUso>(),
    sp.GetRequiredService<IObtenerZonaPorIdCasoDeUso>(),
    sp.GetRequiredService<IObtenerZonaPorIdAffinityCasoDeUso>(),
    sp.GetRequiredService<IObtenerContextoZonaUsuarioCasoDeUso>()));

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

// Configurar autorización de permisos (middleware)
builder.Services.ConfigurarAutorizacionPermisos(builder.Configuration);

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

// Routing debe estar primero para que los middlewares siguientes funcionen correctamente
app.UseRouting();

// CORS debe estar después de UseRouting() pero antes de UseAuthentication()
app.UseCors("AllowAll");

// Middleware de autenticación JWT (valida token en cada petición)
app.UseAutenticacionJwt();

// Middleware de autorización de permisos
app.UseAutorizacionPermisos();

// Middleware de autenticación de ASP.NET Core (requerido para [Authorize])
app.UseAuthentication();

app.UseAuthorization();

// SignalR Hub debe estar después de UseRouting()
app.MapHub<SaludSa.Usuarios.Infraestructura.Servicios.BulkLoadJobHub>("/hubs/bulk-load");

// Solo en desarrollo local: gRPC-Web sobre HTTP/1.1 (evita HTTP_1_1_REQUIRED). En despliegue se usa gRPC nativo.
if (app.Environment.IsDevelopment())
{
    app.UseGrpcWeb();
}

// IMPORTANTE: Mapear servicios gRPC ANTES de MapControllers para evitar conflictos
// gRPC necesita estar en el pipeline antes de los controladores REST
var usuariosGrpc = app.MapGrpcService<UsuariosServicioGrpc>();
if (app.Environment.IsDevelopment())
{
    usuariosGrpc.EnableGrpcWeb();
}

app.MapControllers();

// Endpoint de salud para gRPC
app.MapGet("/", () => "Usuarios API con gRPC en puerto 5012. Use un cliente gRPC para conectarse.");

await app.RunAsync();