using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Infraestructura.Adaptadores;
using SaludSa.Catalogos.Nucleo;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Infraestructura;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Infraestructura.Autenticacion;
using SaludSa.Compartido.Infraestructura.Autorizacion;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Catalogos.Api.Grpc;
using SaludSa.Catalogos.Api.Grpc.Dependencias;
using SaludSa.Catalogos.Api.Servicios;
using SaludSa.Catalogos.Api.Configuracion;
using CorsConfigOptions = SaludSa.Compartido.Infraestructura.CorsOptions;

var builder = WebApplication.CreateBuilder(args);

// ============================================
// CONFIGURACIÓN COMPARTIDA + KEY VAULT
// ============================================
ConfigurarConfiguracionCompartida(builder);

// ============================================
// REGISTRAR SERVICIO DE KEY VAULT
// ============================================
ConfigurarKeyVault(builder);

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

// Servicios de precarga
ConfigurarServiciosPrecarga(builder);

// CORS (configurado desde appsettings)
ConfigurarCors(builder);

var app = builder.Build();

// ============================================
// VALIDAR CONFIGURACION CRITICA
// ============================================
var cacheOptions = app.Services.GetRequiredService<IOptions<CacheOptions>>().Value;
var precargaOptions = app.Services.GetRequiredService<IOptions<PrecargaOptions>>().Value;
var affinityClienteOptions = app.Services.GetRequiredService<IOptions<SaludSa.Compartido.Infraestructura.Clientes.AffinityClienteOptions>>().Value;

ValidarConfiguracionCache(cacheOptions);
ValidarConfiguracionPrecarga(precargaOptions);
ValidarCredencialesAffinity(affinityClienteOptions);

// Log de confirmacion
var loggerEventGrid = app.Services.GetRequiredService<SaludSa.Compartido.Logging.Abstractions.ILoggerPort>();

// ============================================
// PRECARGA CONDICIONAL ANTES DE ABRIR PUERTOS
// ============================================
if (precargaOptions.HabilitarPrecargaAutomatica!.Value)
{
    try
    {
        using var scope = app.Services.CreateScope();
        var cache = scope.ServiceProvider.GetRequiredService<SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios.IServicioCache>();
        var precargaEstado = app.Services.GetRequiredService<IServicioEstadoPrecarga>();

        // Verificar si Redis ya tiene datos (clave de referencia)
        var tieneData = await cache.ExisteAsync("affinity:catalogos:provincias", CancellationToken.None);

        if (!tieneData)
        {
            var ejecutorPrecarga = new EjecutorPrecargaInicialServicio(scope, cache, precargaEstado, loggerEventGrid);
            await ejecutorPrecarga.EjecutarPrecargaConLockAsync(CancellationToken.None);
        }
        else
        {
            precargaEstado.MarcarCompletada();
        }
    }
    catch (Exception ex)
    {
        // La precarga falló, pero el microservicio debe seguir iniciando
        loggerEventGrid.Error(
            "Error durante la precarga inicial. El microservicio continuará iniciando sin precarga.",
            ex,
            new System.Collections.Generic.Dictionary<string, string>());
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

// Deshabilitar HTTPS redirection en desarrollo para evitar problemas con gRPC
// gRPC usa HTTP/2 sin TLS en desarrollo local
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseRouting();

// Middleware de autenticación JWT (valida token en cada petición)
app.UseAutenticacionJwt();

// Middleware de autorización de permisos
app.UseAutorizacionPermisos();

app.UseAuthorization();
app.MapControllers();

// Mapear servicio gRPC
app.MapGrpcService<CatalogosServicioGrpc>();

await app.RunAsync();

static void ValidarConfiguracionCache(CacheOptions cacheOptions)
{
    if (!cacheOptions.ExpiracionCatalogosHoras.HasValue || cacheOptions.ExpiracionCatalogosHoras.Value <= 0)
    {
        throw new InvalidOperationException(
            "Cache:ExpiracionCatalogosHoras no esta configurado o es invalido. " +
            MensajesConfiguracion.VerificarSeccionCache);
    }

    if (!cacheOptions.ExpiracionPlanesHoras.HasValue || cacheOptions.ExpiracionPlanesHoras.Value <= 0)
    {
        throw new InvalidOperationException(
            "Cache:ExpiracionPlanesHoras no esta configurado o es invalido. " +
            MensajesConfiguracion.VerificarSeccionCache);
    }
}

static void ValidarConfiguracionPrecarga(PrecargaOptions precargaOptions)
{
    if (!precargaOptions.HabilitarPrecargaAutomatica.HasValue)
    {
        throw new InvalidOperationException(
            "Precarga:HabilitarPrecargaAutomatica no esta configurado. " +
            MensajesConfiguracion.VerificarSeccionPrecarga);
    }

    if (!precargaOptions.DelayInicialSegundos.HasValue || precargaOptions.DelayInicialSegundos.Value < 0)
    {
        throw new InvalidOperationException(
            "Precarga:DelayInicialSegundos no esta configurado o es invalido. " +
            MensajesConfiguracion.VerificarSeccionPrecarga);
    }

    if (!precargaOptions.IntervaloRenovacionHoras.HasValue || precargaOptions.IntervaloRenovacionHoras.Value <= 0)
    {
        throw new InvalidOperationException(
            "Precarga:IntervaloRenovacionHoras no esta configurado o es invalido. " +
            MensajesConfiguracion.VerificarSeccionPrecarga);
    }

    if (!precargaOptions.LimpiarCacheAntesDePrecarga.HasValue)
    {
        throw new InvalidOperationException(
            "Precarga:LimpiarCacheAntesDePrecarga no esta configurado. " +
            MensajesConfiguracion.VerificarSeccionPrecarga);
    }
}

static void ConfigurarConfiguracionCompartida(WebApplicationBuilder builder)
{
    builder.Configuration.AddJsonFile(
        Path.Combine(builder.Environment.ContentRootPath, "..", "..", "SaludSa.Compartido", "shared-settings.json"),
        optional: true,
        reloadOnChange: true);
    builder.Configuration.AddKeyVaultIfConfigured();
}

static void ConfigurarKeyVault(WebApplicationBuilder builder)
{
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
}

static void ConfigurarServicios(WebApplicationBuilder builder)
{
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
}

static void ConfigurarOpciones(WebApplicationBuilder builder)
{
    // Configurar opciones de caché
    builder.Services.Configure<CacheOptions>(
        builder.Configuration.GetSection(CacheOptions.SectionName));

    // Configurar opciones de precarga automática
    builder.Services.Configure<PrecargaOptions>(
        builder.Configuration.GetSection(PrecargaOptions.SectionName));

    // Configurar opciones de CORS
    builder.Services.Configure<CorsConfigOptions>(
        builder.Configuration.GetSection(CorsConfigOptions.SectionName));

    // Configurar opciones de catálogos de Affinity (Dictionary dinámico con CatalogoConfig)
    builder.Services.Configure<AffinityEndpointsOptions>(options =>
    {
        options.Catalogos = builder.Configuration
            .GetSection(AffinityEndpointsOptions.SectionName)
            .Get<Dictionary<string, CatalogoConfig>>() ?? new Dictionary<string, CatalogoConfig>();
    });

    // Las credenciales de Affinity ahora se configuran en el cliente compartido
    // No es necesario configurarlas aquí
}

static void ConfigurarCapasAplicacion(WebApplicationBuilder builder)
{
    builder.Services.AgregarInfraestructuraCompartida(builder.Configuration);
    
    // Cliente HTTP compartido para Affinity (arquitectura hexagonal)
    builder.Services.AgregarAffinityCliente(builder.Configuration);
    
    builder.Services.AgregarNucleoCatalogos();
    builder.Services.AgregarInfraestructuraCatalogos(builder.Configuration);
    
    // Autenticación JWT
    builder.Services.AgregarAutenticacionJwt(builder.Configuration);
    
    // Configurar autorización de permisos (middleware)
    builder.Services.ConfigurarAutorizacionPermisos(builder.Configuration);
}

static void ConfigurarLogging(WebApplicationBuilder builder)
{
    var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Catalogos.Api";
    builder.Services.AgregarLoggingEventGrid(builder.Configuration, servicioOrigen);
}

static void ConfigurarGrpc(WebApplicationBuilder builder)
{
    builder.Services.AddGrpc();
    builder.Services.AddGrpcReflection();

    // Registrar dependencias agrupadas para CatalogosServicioGrpc (reduce parámetros del constructor)
    builder.Services.AddScoped<DependenciasCasosDeUsoCatalogos>(sp =>
        new DependenciasCasosDeUsoCatalogos(
            sp.GetRequiredService<IPrecargarCatalogosCasoDeUso>(),
            sp.GetRequiredService<IObtenerCatalogoPorClaveGrpcCasoDeUso>(),
            sp.GetRequiredService<IObtenerCatalogoDetallesCasoDeUso>(),
            sp.GetRequiredService<IObtenerPlanesConPreciosCasoDeUso>(),
            sp.GetRequiredService<IRegistrarPersonaCasoDeUso>(),
            sp.GetRequiredService<IRegistrarPropiedadCasoDeUso>(),
            sp.GetRequiredService<IObtenerPlantillasCertificadoCasoDeUso>()));
}

static void ConfigurarServiciosPrecarga(WebApplicationBuilder builder)
{
    // Servicio de estado de precarga (Singleton para compartir estado)
    builder.Services.AddSingleton<IServicioEstadoPrecarga, ServicioEstadoPrecarga>();

    // Servicio de precarga automática en background (renovación cada 24h)
    builder.Services.AddHostedService<ServicioPrecargaCatalogos>();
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

static void ConfigurarCorsConOpciones(CorsPolicyBuilder policy, CorsConfigOptions corsOptions)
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

static void ConfigurarCorsDesarrollo(CorsPolicyBuilder policy, CorsConfigOptions? corsOptions)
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

static void ValidarCredencialesAffinity(SaludSa.Compartido.Infraestructura.Clientes.AffinityClienteOptions affinityCredenciales)
{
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
}