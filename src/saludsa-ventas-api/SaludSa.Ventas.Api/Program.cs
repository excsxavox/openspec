using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Infraestructura.Autenticacion;
using SaludSa.Compartido.Infraestructura.Autorizacion;
using SaludSa.Compartido.Infraestructura.Persistencia;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Compartido.Utilities.JsonConverters;
using SaludSa.Ventas.Infraestructura;
using SaludSa.Ventas.Infraestructura.DbContext;
using SaludSa.Ventas.Core;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Configuracion;
using SaludSa.Ventas.Api.Servicios.Incentivos;

var builder = WebApplication.CreateBuilder(args);

// Métodos auxiliares para reducir complejidad cognitiva
static void ConfigurarKeyVault(WebApplicationBuilder builder)
{
    builder.Services.AddMemoryCache();
    builder.Services.Configure<OpcionesKeyVault>(
        builder.Configuration.GetSection("KeyVault"));
    
    builder.Services.PostConfigure<OpcionesKeyVault>(options =>
    {
        if (string.IsNullOrEmpty(options.UrlKeyVault))
        {
            options.UrlKeyVault = builder.Configuration["KeyVault:VaultUri"] ?? string.Empty;
        }
    });

    builder.Services.AddSingleton<IServicioKeyVault, ServicioKeyVault>();
}

static void ConfigurarOpcionesIncentivosPuntosCache(WebApplicationBuilder builder)
{
    builder.Services.Configure<IncentivosPuntosCacheOpciones>(
        builder.Configuration.GetSection(IncentivosPuntosCacheOpciones.NombreSeccion));
}

static void ConfigurarDbContext(WebApplicationBuilder builder)
{
    // Configuración común para DbContext
    Action<IServiceProvider, DbContextOptionsBuilder> configurarOptions = (sp, options) =>
    {
        var nombreSecreto = builder.Configuration["KeyVault:VentasConnectionSecret"];
        if (string.IsNullOrEmpty(nombreSecreto))
        {
            throw new InvalidOperationException(
                "No se encontró la configuración de KeyVault:VentasConnectionSecret en appsettings.json");
        }

        var keyVault = sp.GetRequiredService<IServicioKeyVault>();
        var cadenaConexion = keyVault.ObtenerSecretoAsync(nombreSecreto)
            .GetAwaiter()
            .GetResult();

        if (string.IsNullOrEmpty(cadenaConexion))
        {
            throw new InvalidOperationException(
                $"No se encontró el secreto '{nombreSecreto}' en Key Vault o está vacío");
        }

        options.UseSqlServer(cadenaConexion, sqlOptions =>
        {
            sqlOptions.CommandTimeout(120); // Aumentado a 2 minutos para operaciones que incluyen descarga de imágenes
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null);
            sqlOptions.MigrationsAssembly(typeof(VentasDbContext).Assembly.FullName);
        });

        var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Ventas.Api";
        var httpContextAccessor = sp.GetService<Microsoft.AspNetCore.Http.IHttpContextAccessor>();
        options.AddInterceptors(new SaludSa.Compartido.Infraestructura.Persistencia.RellenarAuditoriaEntidadInterceptor(httpContextAccessor));
        var auditoria = sp.GetService<SaludSa.Compartido.Logging.Abstractions.IAuditoriaPort>();
        if (auditoria != null)
        {
            options.AddInterceptors(new SaludSa.Compartido.Logging.EventGrid.AuditoriaInterceptor(auditoria, httpContextAccessor, servicioOrigen));
        }
    };

    // Registrar DbContext scoped (para operaciones normales con Unit of Work)
    builder.Services.AddDbContext<VentasDbContext>(configurarOptions);
    
    // Registrar factory personalizado como Singleton (usa IServicioKeyVault que es Singleton, no hay conflicto)
    // Esto evita problemas de ciclo de vida con servicios scoped
    builder.Services.AddSingleton<IDbContextFactory<VentasDbContext>, VentasDbContextFactory>();
}

static void ConfigurarCors(WebApplicationBuilder builder)
{
    builder.Services.AddCors(options =>
    {
        var corsOptions = builder.Configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>();
        
        options.AddPolicy("PermitirTodo", policy =>
        {
            // Si hay configuración válida, usarla
            if (corsOptions != null && 
                corsOptions.AllowedOrigins != null && corsOptions.AllowedOrigins.Length > 0 &&
                corsOptions.AllowedMethods != null && corsOptions.AllowedMethods.Length > 0 &&
                corsOptions.AllowedHeaders != null && corsOptions.AllowedHeaders.Length > 0)
            {
                policy.WithOrigins(corsOptions.AllowedOrigins)
                      .WithMethods(corsOptions.AllowedMethods)
                      .WithHeaders(corsOptions.AllowedHeaders);

                if (corsOptions.ExposedHeaders != null && corsOptions.ExposedHeaders.Length > 0)
                {
                    policy.WithExposedHeaders(corsOptions.ExposedHeaders);
                }
            }
            // En desarrollo sin configuración: permitir localhost
            else if (builder.Environment.IsDevelopment())
            {
                policy.SetIsOriginAllowed(origin =>
                    {
                        var uri = new Uri(origin);
                        return uri.Host == "localhost" || uri.Host == "127.0.0.1";
                    })
                    .AllowAnyMethod()
                    .AllowAnyHeader()
                    .AllowCredentials();
            }
            // En producción sin configuración: lanzar excepción
            else
            {
                throw new InvalidOperationException(
                    $"La sección '{CorsOptions.SectionName}' debe estar configurada en appsettings.json con " +
                    "AllowedOrigins, AllowedMethods y AllowedHeaders para entornos de producción.");
            }
        });
    });
}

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
ConfigurarKeyVault(builder);
ConfigurarOpcionesIncentivosPuntosCache(builder);

// Configurar servicios (IHttpContextAccessor para adaptadores que obtienen usuario/token en casos de uso)
builder.Services.AddHttpContextAccessor();
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        // Agregar converters para formatear fechas como dd/MM/yyyy
        options.JsonSerializerOptions.Converters.Add(new DateTimeJsonConverter());
        options.JsonSerializerOptions.Converters.Add(new NullableDateTimeJsonConverter());
    });

// gRPC (mensajes grandes: dataset completo para exportación desde Reportes)
builder.Services.AddGrpc(options =>
{
    options.MaxReceiveMessageSize = 16 * 1024 * 1024;
    options.MaxSendMessageSize = 16 * 1024 * 1024;
});
builder.Services.AddGrpcReflection();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "SaludSa Ventas API", Version = "v1" });

    // Evitar conflicto de schemaId cuando existen varios tipos con el mismo nombre (ej. ZonificacionVentaDto en distintos namespaces)
    c.CustomSchemaIds(type => type.FullName?.Replace("+", ".") ?? type.Name);

    // Configurar autenticación JWT Bearer en Swagger
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header usando el esquema Bearer. Ingrese su token JWT en el campo de abajo.",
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

ConfigurarDbContext(builder);


// Capas de la aplicación
builder.Services.AgregarInfraestructuraCompartida(builder.Configuration);
builder.Services.AgregarNucleoVentas();
builder.Services.AgregarInfraestructuraVentas(builder.Configuration);
builder.Services.AddScoped<IConsultarIncentivoMisVentasRespuestaOrquestadorServicio, ConsultarIncentivoMisVentasRespuestaOrquestadorServicio>();
builder.Services.AddScoped<IIncentivosPorPuntosConsultaAgenciaTablaServicio, IncentivosPorPuntosConsultaAgenciaTablaServicio>();

// Logging y Auditoría con Event Grid
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Ventas.Api";
builder.Services.AgregarLoggingEventGrid(builder.Configuration, servicioOrigen);

// Autenticación JWT
builder.Services.AgregarAutenticacionJwt(builder.Configuration);

// Configurar autorización de permisos (middleware)
builder.Services.ConfigurarAutorizacionPermisos(builder.Configuration);

// CORS (configurado desde appsettings)
ConfigurarCors(builder);

// HttpClient para proxy
builder.Services.AddHttpClient();

var app = builder.Build();

await app.AplicarMigracionesEsquemaSiCorrespondeAsync<VentasDbContext>();

// Opciones de JSON reutilizadas para la respuesta de error 500 (evitar crear instancia en cada serialización)
var jsonOptionsErrorResponse = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    WriteIndented = true
};

// En Development: devolver errores 500 en JSON para ver el mensaje (p. ej. con curl)
if (app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(appError =>
    {
        appError.Run(async context =>
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";
            var feature = context.Features.Get<IExceptionHandlerPathFeature>();
            var ex = feature?.Error;
            var body = new
            {
                message = ex?.Message ?? "Error interno del servidor",
                detail = ex?.StackTrace,
                type = ex?.GetType().FullName
            };
            await context.Response.WriteAsync(
                JsonSerializer.Serialize(body, jsonOptionsErrorResponse));
        });
    });
}

// Configurar pipeline HTTP - Swagger disponible en todos los entornos
app.UseSwagger();
app.UseSwaggerUI();

app.UseCors("PermitirTodo");

// Deshabilitar HTTPS redirection en desarrollo para evitar 307 redirects
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseRouting();

// Middleware de autenticación JWT (valida token en cada petición)
app.UseAutenticacionJwt();

// Middleware de autorización de permisos
app.UseAutorizacionPermisos(_ => { });

// Middleware de autenticación de ASP.NET Core (requerido para [Authorize])
app.UseAuthentication();

app.UseAuthorization();

// Mapear servicios gRPC (antes de MapControllers)
app.MapGrpcService<SaludSa.Ventas.Api.Grpc.DigitalizacionServicioGrpc>();
app.MapGrpcService<SaludSa.Ventas.Api.Grpc.VentasIncentivosReporteServicioGrpc>();
app.MapGrpcService<SaludSa.Ventas.Api.Grpc.VentasIncentivosPuntosServicioGrpc>();

app.MapControllers();

await app.RunAsync();
