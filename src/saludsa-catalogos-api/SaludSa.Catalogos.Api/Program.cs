using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Infraestructura.Adaptadores;
using SaludSa.Catalogos.Nucleo;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Infraestructura;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Catalogos.Api.Grpc;
using SaludSa.Catalogos.Api.Servicios;
using SaludSa.Compartido.Logging.KeyVault;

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
    
// PostConfigure para mapear VaultUri a UrlKeyVault si es necesario (compatibilidad con shared-settings.json)
builder.Services.PostConfigure<OpcionesKeyVault>(options =>
{
    if (string.IsNullOrEmpty(options.UrlKeyVault))
    {
        options.UrlKeyVault = builder.Configuration["KeyVault:VaultUri"] ?? string.Empty;
    }
});

builder.Services.AddSingleton<IServicioKeyVault, ServicioKeyVault>();

// Configurar servicios
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        // Convertir floats a ints automáticamente (ej: 1.0 → 1, 13.0 → 13)
        options.JsonSerializerOptions.Converters.Add(new ConvertidorJsonFlotanteAEntero());
    });

// Configuración global de JsonSerializerOptions para servicios internos
// (gRPC client, Affinity client, etc.)
builder.Services.Configure<System.Text.Json.JsonSerializerOptions>(options =>
{
    options.PropertyNameCaseInsensitive = true;
    options.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    options.Converters.Add(new ConvertidorJsonFlotanteAEntero());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "SaludSa Catálogos API", Version = "v1" });
});

// Configurar opciones de caché
builder.Services.Configure<CacheOptions>(
    builder.Configuration.GetSection(CacheOptions.SectionName));

// Configurar opciones de precarga automática
builder.Services.Configure<PrecargaOptions>(
    builder.Configuration.GetSection(PrecargaOptions.SectionName));

// Configurar opciones de catálogos de Affinity (Dictionary dinámico con CatalogoConfig)
builder.Services.Configure<AffinityEndpointsOptions>(options =>
{
    options.Catalogos = builder.Configuration
        .GetSection(AffinityEndpointsOptions.SectionName)
        .Get<Dictionary<string, CatalogoConfig>>() ?? new Dictionary<string, CatalogoConfig>();
});

// Configurar credenciales de Affinity desde Key Vault
builder.Services.Configure<AffinityCredencialesOptions>(options =>
{
    options.Username = builder.Configuration["Affinity:Username"] ?? "";
    options.Password = builder.Configuration["Affinity:Password"] ?? "";
    options.BaseUrl = builder.Configuration["Affinity:BaseUrl"] ?? "";
});

// Capas de la aplicación
builder.Services.AgregarInfraestructuraCompartida(builder.Configuration);
builder.Services.AgregarNucleoCatalogos();
builder.Services.AgregarInfraestructuraCatalogos(builder.Configuration);

// Logging y Auditoría con Event Grid
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Catalogos.Api";
builder.Services.AgregarLoggingEventGrid(builder.Configuration, servicioOrigen);

// gRPC
builder.Services.AddGrpc();
builder.Services.AddGrpcReflection();

// Servicio de estado de precarga (Singleton para compartir estado)
builder.Services.AddSingleton<IServicioEstadoPrecarga, ServicioEstadoPrecarga>();

// Servicio de precarga automática en background (renovación cada 24h)
builder.Services.AddHostedService<ServicioPrecargaCatalogos>();

// CORS (para desarrollo y gRPC)
builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirTodo", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader()
              .WithExposedHeaders("Grpc-Status", "Grpc-Message", "Grpc-Encoding", "Grpc-Accept-Encoding");
    });
});

var app = builder.Build();

// ============================================
// VALIDAR CONFIGURACION CRITICA
// ============================================
var cacheOptions = app.Services.GetRequiredService<IOptions<CacheOptions>>().Value;
var precargaOptions = app.Services.GetRequiredService<IOptions<PrecargaOptions>>().Value;
var affinityCredenciales = app.Services.GetRequiredService<IOptions<AffinityCredencialesOptions>>().Value;

// Validar Cache
if (!cacheOptions.ExpiracionCatalogosHoras.HasValue || cacheOptions.ExpiracionCatalogosHoras.Value <= 0)
{
    throw new InvalidOperationException(
        "Cache:ExpiracionCatalogosHoras no esta configurado o es invalido. " +
        "Verifica la seccion 'Cache' en appsettings.json o Key Vault");
}

if (!cacheOptions.ExpiracionPlanesHoras.HasValue || cacheOptions.ExpiracionPlanesHoras.Value <= 0)
{
    throw new InvalidOperationException(
        "Cache:ExpiracionPlanesHoras no esta configurado o es invalido. " +
        "Verifica la seccion 'Cache' en appsettings.json o Key Vault");
}

// Validar Precarga
if (!precargaOptions.HabilitarPrecargaAutomatica.HasValue)
{
    throw new InvalidOperationException(
        "Precarga:HabilitarPrecargaAutomatica no esta configurado. " +
        "Verifica la seccion 'Precarga' en appsettings.json o Key Vault");
}

if (!precargaOptions.DelayInicialSegundos.HasValue || precargaOptions.DelayInicialSegundos.Value < 0)
{
    throw new InvalidOperationException(
        "Precarga:DelayInicialSegundos no esta configurado o es invalido. " +
        "Verifica la seccion 'Precarga' en appsettings.json o Key Vault");
}

if (!precargaOptions.IntervaloRenovacionHoras.HasValue || precargaOptions.IntervaloRenovacionHoras.Value <= 0)
{
    throw new InvalidOperationException(
        "Precarga:IntervaloRenovacionHoras no esta configurado o es invalido. " +
        "Verifica la seccion 'Precarga' en appsettings.json o Key Vault");
}

if (!precargaOptions.LimpiarCacheAntesDePrecarga.HasValue)
{
    throw new InvalidOperationException(
        "Precarga:LimpiarCacheAntesDePrecarga no esta configurado. " +
        "Verifica la seccion 'Precarga' en appsettings.json o Key Vault");
}

// Validar Credenciales de Affinity (Key Vault)
if (string.IsNullOrEmpty(affinityCredenciales.BaseUrl))
{
    throw new InvalidOperationException(
        "Affinity:BaseUrl no esta configurado. " +
        "Verifica que el Key Vault este configurado correctamente y contenga la clave 'Affinity--BaseUrl'");
}

if (string.IsNullOrEmpty(affinityCredenciales.Username))
{
    throw new InvalidOperationException(
        "Affinity:Username no esta configurado. " +
        "Verifica que el Key Vault este configurado correctamente y contenga la clave 'Affinity--Username'");
}

if (string.IsNullOrEmpty(affinityCredenciales.Password))
{
    throw new InvalidOperationException(
        "Affinity:Password no esta configurado. " +
        "Verifica que el Key Vault este configurado correctamente y contenga la clave 'Affinity--Password'");
}

// Log de confirmacion
var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation(
    "Configuracion de cache validada - Catalogos: {CatalogosHoras}h, Planes: {PlanesHoras}h",
    cacheOptions.ExpiracionCatalogosHoras.Value,
    cacheOptions.ExpiracionPlanesHoras.Value);

logger.LogInformation(
    "Credenciales de Affinity validadas - BaseUrl: {BaseUrl}, Username: {Username}",
    affinityCredenciales.BaseUrl,
    affinityCredenciales.Username);

logger.LogInformation(
    "Configuracion de precarga validada - Habilitada: {Habilitada}, Delay: {Delay}s, Intervalo: {Intervalo}h, LimpiarCache: {Limpiar}",
    precargaOptions.HabilitarPrecargaAutomatica.Value,
    precargaOptions.DelayInicialSegundos.Value,
    precargaOptions.IntervaloRenovacionHoras.Value,
    precargaOptions.LimpiarCacheAntesDePrecarga.Value);

// ============================================
// PRECARGA CONDICIONAL ANTES DE ABRIR PUERTOS
// ============================================
if (precargaOptions.HabilitarPrecargaAutomatica!.Value)
{
    using var scope = app.Services.CreateScope();
    var cache = scope.ServiceProvider.GetRequiredService<SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios.IServicioCache>();
    var precargaEstado = app.Services.GetRequiredService<IServicioEstadoPrecarga>();
    
    // Verificar si Redis ya tiene datos (clave de referencia)
    var tieneData = await cache.ExisteAsync("affinity:catalogos:provincias", CancellationToken.None);
    
    if (!tieneData)
    {
        logger.LogInformation("========================================");
        logger.LogInformation("Redis vacio. Ejecutando precarga inicial con lock distribuido...");
        logger.LogInformation("========================================");
        
        // Intentar obtener lock distribuido (solo un pod precargará)
        var lockKey = "affinity:precarga:lock";
        var lockValue = Guid.NewGuid().ToString();
        var lockExpiracion = TimeSpan.FromMinutes(5); // Lock expira en 5 min (por si el pod falla)
        
        var obtuveLock = await cache.IntentarObtenerLockAsync(lockKey, lockValue, lockExpiracion, CancellationToken.None);
        
        if (obtuveLock)
        {
            try
            {
                // Este pod ganó el lock, él hace la precarga
                logger.LogInformation("Lock distribuido obtenido. Este pod ejecutara la precarga.");
                
                var precargaCasoDeUso = scope.ServiceProvider
                    .GetRequiredService<SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos.IPrecargarCatalogosCasoDeUso>();
                
                var resultado = await precargaCasoDeUso.EjecutarAsync(null, CancellationToken.None);
                
                logger.LogInformation(
                    "Precarga inicial completada: {Cantidad} catalogos actualizados",
                    resultado.CatalogosActualizados);
                
                precargaEstado.MarcarCompletada();
            }
            finally
            {
                // Liberar el lock
                await cache.LiberarLockAsync(lockKey, lockValue, CancellationToken.None);
            }
        }
        else
        {
            // Otro pod está precargando, esperamos a que termine
            logger.LogInformation("Otro pod esta precargando. Esperando a que complete...");
            
            var intentos = 0;
            var maxIntentos = 40; // 40 intentos * 5s = 200 segundos (3.3 minutos)
            
            while (intentos < maxIntentos)
            {
                await Task.Delay(TimeSpan.FromSeconds(5), CancellationToken.None);
                
                if (await cache.ExisteAsync("affinity:catalogos:provincias", CancellationToken.None))
                {
                    logger.LogInformation("Precarga completada por otro pod. Este pod esta listo.");
                    precargaEstado.MarcarCompletada();
                    break;
                }
                
                intentos++;
                
                if (intentos % 6 == 0) // Log cada 30 segundos
                {
                    logger.LogInformation("Esperando precarga... ({Segundos}s transcurridos)", intentos * 5);
                }
            }
            
            if (intentos >= maxIntentos)
            {
                logger.LogWarning(
                    "Timeout esperando precarga. El pod continuara de todas formas. " +
                    "Los catalogos se cargaran bajo demanda.");
            }
        }
    }
    else
    {
        logger.LogInformation("Redis ya tiene datos. Saltando precarga inicial.");
        precargaEstado.MarcarCompletada();
    }
}

// Configurar pipeline HTTP
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapGrpcReflectionService(); // Para testing con grpcurl/grpcui
}

app.UseCors("PermitirTodo");
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Mapear servicio gRPC
app.MapGrpcService<CatalogosServicioGrpc>();

app.Run();

