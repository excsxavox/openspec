using SaludSa.Digitalizacion.Api.Grpc;
using SaludSa.Digitalizacion.Infraestructura;
using SaludSa.Digitalizacion.Nucleo;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Infraestructura.Autenticacion;
using SaludSa.Compartido.Infraestructura.Autorizacion;
using CorsConfigOptions = SaludSa.Compartido.Infraestructura.CorsOptions;

var builder = WebApplication.CreateBuilder(args);

// ============================================
// CONFIGURACIÓN DE KESTREL PARA gRPC (HTTP/2)
// ============================================
// Habilitar HTTP/2 sin TLS a nivel de aplicación (requerido para gRPC en desarrollo)
AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);

// Configurar Kestrel para permitir HTTP/1 y HTTP/2 (siempre, no solo en desarrollo)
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
// CONFIGURACIÓN COMPARTIDA + KEY VAULT
// ============================================
builder.ConfigurarConfiguracionCompartida();
builder.Services.ConfigurarKeyVault(builder.Configuration);

// Configurar servicios
ConfigurarServicios(builder);

// Configurar opciones
ConfigurarOpciones(builder);

// Capas de la aplicación
ConfigurarCapasAplicacion(builder);

// Logging y Auditoría con Event Grid
ConfigurarLogging(builder);

// gRPC
ConfigurarGrpc(builder);

// CORS (configurado desde appsettings)
ConfigurarCors(builder);

var app = builder.Build();

// ============================================
// VALIDAR CONFIGURACION CRITICA
// ============================================
ValidarConfiguracionBlobStorage(builder.Configuration);

// Configurar pipeline HTTP
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapGrpcReflectionService(); // Para testing con grpcurl/grpcui
}

app.UseCors("PermitirTodo");
// app.UseHttpsRedirection(); // Comentado para desarrollo local sin certificado SSL

// Routing debe estar antes de MapGrpcService y MapControllers
app.UseRouting();

app.UseAuthorization();

// Mapear controladores REST primero
app.MapControllers();

// Mapear servicio gRPC después de MapControllers
app.MapGrpcService<DigitalizacionServicioGrpc>();

await app.RunAsync();


static void ConfigurarServicios(WebApplicationBuilder builder)
{
    builder.Services.AddControllers()
        .AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
            options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        });

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new() { Title = "SaludSa Digitalización API", Version = "v1" });
    });
}

static void ConfigurarOpciones(WebApplicationBuilder builder)
{
    // Configurar opciones de CORS
    builder.Services.Configure<CorsConfigOptions>(
        builder.Configuration.GetSection(CorsConfigOptions.SectionName));
}

static void ConfigurarCapasAplicacion(WebApplicationBuilder builder)
{
    builder.Services.AgregarInfraestructuraCompartida(builder.Configuration);
    builder.Services.AgregarNucleoDigitalizacion();
    builder.Services.AgregarInfraestructuraDigitalizacion(builder.Configuration);
    
    // Autenticación JWT
    builder.Services.AgregarAutenticacionJwt(builder.Configuration);
    
    // Configurar autorización de permisos (middleware)
    builder.Services.ConfigurarAutorizacionPermisos(builder.Configuration);
}

static void ConfigurarLogging(WebApplicationBuilder builder)
{
    var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Digitalizacion.Api";
    builder.Services.AgregarLoggingEventGrid(builder.Configuration, servicioOrigen);
}

static void ConfigurarGrpc(WebApplicationBuilder builder)
{
    builder.Services.AddGrpc();
    builder.Services.AddGrpcReflection();
}

static void ConfigurarCors(WebApplicationBuilder builder)
{
    builder.Services.AddCors(options =>
    {
        var corsOptions = builder.Configuration.GetSection(CorsConfigOptions.SectionName).Get<CorsConfigOptions>();
        
        options.AddPolicy("PermitirTodo", policy =>
        {
            if (TieneConfiguracionCorsValida(corsOptions))
            {
                ConfigurarCorsConOpciones(policy, corsOptions!);
            }
            else if (builder.Environment.IsDevelopment())
            {
                ConfigurarCorsDesarrollo(policy, corsOptions);
            }
            else
            {
                LanzarExcepcionCorsProduccion();
            }
        });
    });
}

static bool TieneConfiguracionCorsValida(CorsConfigOptions? corsOptions)
{
    return corsOptions != null && 
           corsOptions.AllowedOrigins != null && corsOptions.AllowedOrigins.Length > 0 &&
           corsOptions.AllowedMethods != null && corsOptions.AllowedMethods.Length > 0 &&
           corsOptions.AllowedHeaders != null && corsOptions.AllowedHeaders.Length > 0;
}

static void ConfigurarCorsConOpciones(Microsoft.AspNetCore.Cors.Infrastructure.CorsPolicyBuilder policy, CorsConfigOptions corsOptions)
{
    ArgumentNullException.ThrowIfNull(corsOptions);
    
    policy.WithOrigins(corsOptions.AllowedOrigins)
          .WithMethods(corsOptions.AllowedMethods)
          .WithHeaders(corsOptions.AllowedHeaders);

    if (corsOptions.ExposedHeaders != null && corsOptions.ExposedHeaders.Length > 0)
    {
        policy.WithExposedHeaders(corsOptions.ExposedHeaders);
    }
}

static void ConfigurarCorsDesarrollo(Microsoft.AspNetCore.Cors.Infrastructure.CorsPolicyBuilder policy, CorsConfigOptions? corsOptions)
{
    policy.SetIsOriginAllowed(origin =>
        {
            var uri = new Uri(origin);
            return uri.Host == "localhost" || uri.Host == "127.0.0.1";
        })
        .AllowAnyMethod()
        .AllowAnyHeader()
        .AllowCredentials();
    
    if (corsOptions?.ExposedHeaders != null && corsOptions.ExposedHeaders.Length > 0)
    {
        policy.WithExposedHeaders(corsOptions.ExposedHeaders);
    }
}

static void LanzarExcepcionCorsProduccion()
{
    throw new InvalidOperationException(
        $"La sección '{CorsConfigOptions.SectionName}' debe estar configurada en appsettings.json con " +
        "AllowedOrigins, AllowedMethods y AllowedHeaders para entornos de producción.");
}

static void ValidarConfiguracionBlobStorage(IConfiguration configuration)
{
    var secretName = configuration["KeyVault:BlobStorageConnectionSecretName"];
    
    if (string.IsNullOrWhiteSpace(secretName))
    {
        throw new InvalidOperationException(
            "KeyVault:BlobStorageConnectionSecretName no está configurado. " +
            "Agrega esta configuración en appsettings.json o Key Vault con el nombre del secreto (ej: 'AzureStorage--BlobStorage--ConnectionString')");
    }
}
