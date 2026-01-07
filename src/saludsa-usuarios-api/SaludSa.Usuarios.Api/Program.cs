using SaludSa.Usuarios.Api.Grpc;
using SaludSa.Usuarios.Nucleo;
using SaludSa.Usuarios.Infraestructura;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Infraestructura.Autenticacion;
using Microsoft.OpenApi.Models;
 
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
builder.Services.Configure<SaludSa.Compartido.Logging.KeyVault.OpcionesKeyVault>(
    builder.Configuration.GetSection("KeyVault"));
builder.Services.AddSingleton<SaludSa.Compartido.Logging.KeyVault.IServicioKeyVault, 
    SaludSa.Compartido.Logging.KeyVault.ServicioKeyVault>();
 
// Configurar servicios
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SaludSa Usuarios API",
        Version = "v1",
        Description = "API de gestión de usuarios para SaludSa con soporte gRPC"
    });

    // Configurar autenticación JWT en Swagger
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
 
// CORS (para desarrollo)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader()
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
 
// Middleware de autenticación JWT (valida token en cada petición)
app.UseAutenticacionJwt();
 
app.UseAuthorization();
app.MapControllers();
 
// Mapear servicios gRPC
app.MapGrpcService<UsuariosServicioGrpc>();
 
// Endpoint de salud para gRPC
app.MapGet("/", () => "Usuarios API con gRPC en puerto 5012. Use un cliente gRPC para conectarse.");
 
await app.RunAsync();