using System.Text.Json;
using System.Text.Json.Serialization;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Infraestructura.Autenticacion;
using SaludSa.Compartido.Infraestructura.Autorizacion;
using Reportes.Api.Servicios;
using Reportes.Aplicacion;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura;
using Reportes.Infraestructura.Servicios;
using Microsoft.OpenApi.Models;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.KeyVault;

var builder = WebApplication.CreateBuilder(args);

// ============================================
// CONFIGURACIÓN COMPARTIDA + KEY VAULT (igual que Autenticación)
// ============================================
builder.ConfigurarConfiguracionCompartida();
builder.Services.ConfigurarKeyVault(builder.Configuration);
// Mismo patrón que Ventas: si solo existe KeyVault:VaultUri en App Service, usarlo como UrlKeyVault
builder.Services.PostConfigure<OpcionesKeyVault>(options =>
{
    if (string.IsNullOrWhiteSpace(options.UrlKeyVault))
        options.UrlKeyVault = builder.Configuration["KeyVault:VaultUri"] ?? string.Empty;
});

builder.Services.AddHttpContextAccessor();

// Agregar servicios al contenedor
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // IMPORTANTE: Agregar converters personalizados ANTES del JsonStringEnumConverter
        // para que tengan prioridad en la deserialización
        options.JsonSerializerOptions.Converters.Add(new TipoReporteAlertasJsonConverter());
        // Configurar serialización de enums como strings para otros enums
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        // Permitir nombres de propiedades en camelCase
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    });


// Configurar conexión a Microsoft Fabric
builder.Services.AgregarFabricConnection(builder.Configuration, "Fabric");

// Registrar capas de la aplicación
builder.Services.AgregarAplicacion();
builder.Services.AgregarInfraestructura(builder.Configuration);
builder.Services.AddScoped<IEjecutorExportacionReporteServicio, EjecutorExportacionReporteServicio>();
builder.Services.AddScoped<IEjecutorConsultaReporteServicio, EjecutorConsultaReporteServicio>();

// Logging y Auditoría con Event Grid (igual que Autenticación: mismo método y flujo)
builder.Services.ConfigurarLoggingEventGrid(builder.Configuration, "SaludSa.Reportes.Api");

// Cliente gRPC Perfil (para obtener nombre de perfil del usuario en auditorías)
builder.Services.AgregarClienteGrpcPerfil(builder.Configuration);

// gRPC: servicio de descargas para Ventas y otros consumidores
builder.Services.AddGrpc(options =>
{
    options.MaxReceiveMessageSize = 16 * 1024 * 1024;
    options.MaxSendMessageSize = 16 * 1024 * 1024;
});

// Clientes gRPC para exportación (Usuarios: sponsor/datos; BlobStorage: subir Excel)
if (!string.IsNullOrWhiteSpace(builder.Configuration["gRPC:UsuariosUrl"]))
    builder.Services.AgregarClienteGrpcUsuarios(builder.Configuration);
else
    builder.Services.AddScoped<IUsuariosGrpcClient, UsuariosGrpcClientStub>();

if (!string.IsNullOrWhiteSpace(builder.Configuration["gRPC:VentasUrl"]))
{
    builder.Services.AgregarClienteGrpcVentasIncentivosReporte(builder.Configuration);
    builder.Services.AgregarClienteGrpcVentasIncentivosPuntos(builder.Configuration);
}
else
{
    builder.Services.AddScoped<IVentasIncentivosReporteGrpcClient, VentasIncentivosReporteGrpcClientStub>();
    builder.Services.AddScoped<IVentasIncentivosPuntosGrpcClient, VentasIncentivosPuntosGrpcClientStub>();
}

if (!string.IsNullOrWhiteSpace(builder.Configuration["gRPC:BlobStorageUrl"]))
    builder.Services.AgregarClienteGrpcBlobStorage(builder.Configuration);
else
    builder.Services.AddScoped<IBlobStorageGrpcClient, BlobStorageGrpcClientStub>();

if (!string.IsNullOrWhiteSpace(builder.Configuration["gRPC:CatalogosUrl"]))
{
    builder.Services.AgregarClienteGrpcCatalogos(builder.Configuration);
    builder.Services.AddScoped<IResolverNombresCatalogoServicio, ResolverNombresCatalogoServicio>();
}

// Autenticación JWT (igual que Usuarios, Perfil, Ventas: token en cada petición para auditoría y [Authorize])
builder.Services.AgregarAutenticacionJwt(builder.Configuration);

// Configurar autorización de permisos (middleware)
builder.Services.ConfigurarAutorizacionPermisos(builder.Configuration);

// Configurar Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "API de Reportes - SaludSa",
        Version = "v1",
        Description = "API para generación de reportes de ventas y reportes totales",
        Contact = new OpenApiContact
        {
            Name = "Equipo de Desarrollo SaludSa",
            Email = "desarrollo@saludsa.com"
        }
    });

    // Incluir comentarios XML si están disponibles
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

// Configurar CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirTodo", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://localhost:5173", "http://localhost:4200") // Agrega los orígenes de tu frontend
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();  // IMPORTANTE: SignalR requiere AllowCredentials
    });
});


// Configurar logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

var app = builder.Build();

// Configurar el pipeline de HTTP request
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "API Reportes SaludSa v1");
        options.RoutePrefix = string.Empty; // Swagger en la raíz
    });
}

app.UseRouting();

app.UseCors("PermitirTodo");

app.UseAutenticacionJwt();
app.UseAutorizacionPermisos();
app.UseAuthentication();
app.UseAuthorization();

app.MapGrpcService<Reportes.Api.Grpc.DescargasServicioGrpc>();
app.MapControllers();

// Endpoint de bienvenida
app.MapGet("/", () => Results.Ok(new
{
    Mensaje = "API de Reportes SaludSa",
    Version = "1.0.0",
    Documentacion = "/swagger",
    Timestamp = DateTime.Now
}))
.WithName("Root")
.WithTags("Info")
.ExcludeFromDescription();

// Health check endpoint
app.MapGet("/api/reportes/salud", () => Results.Ok(new
{
    Estado = "Saludable",
    Servicio = "SaludSa.Reportes.Api",
    Timestamp = DateTime.Now
}))
.WithName("HealthCheck")
.WithTags("Info")
.ExcludeFromDescription();

await app.RunAsync();
