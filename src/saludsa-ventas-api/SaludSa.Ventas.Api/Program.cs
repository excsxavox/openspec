using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Infraestructura;
using SaludSa.Ventas.Infraestructura.DbContext;
using SaludSa.Ventas.Core;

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
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "SaludSa Ventas API", Version = "v1" });
});

// Configurar opciones de CORS
builder.Services.Configure<CorsOptions>(
    builder.Configuration.GetSection(CorsOptions.SectionName));

builder.Services.AddDbContext<VentasDbContext>((sp, options) =>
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
        sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(30),
            errorNumbersToAdd: null);
        sqlOptions.MigrationsAssembly(typeof(VentasDbContext).Assembly.FullName);
    });
});


// Capas de la aplicación
builder.Services.AgregarInfraestructuraCompartida(builder.Configuration);
builder.Services.AgregarNucleoVentas();
builder.Services.AgregarInfraestructuraVentas(builder.Configuration);

// Logging y Auditoría con Event Grid
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Ventas.Api";
builder.Services.AgregarLoggingEventGrid(builder.Configuration, servicioOrigen);

// CORS (configurado desde appsettings)
builder.Services.AddCors(options =>
{
    var corsOptions = builder.Configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>() ?? new CorsOptions();
    
    options.AddPolicy("PermitirTodo", policy =>
    {
        if (corsOptions.AllowAnyOrigin || corsOptions.AllowedOrigins == null || corsOptions.AllowedOrigins.Length == 0)
        {
            policy.AllowAnyOrigin();
        }
        else
        {
            policy.WithOrigins(corsOptions.AllowedOrigins);
        }

        if (corsOptions.AllowAnyMethod || corsOptions.AllowedMethods == null || corsOptions.AllowedMethods.Length == 0)
        {
            policy.AllowAnyMethod();
        }
        else
        {
            policy.WithMethods(corsOptions.AllowedMethods);
        }

        if (corsOptions.AllowAnyHeader || corsOptions.AllowedHeaders == null || corsOptions.AllowedHeaders.Length == 0)
        {
            policy.AllowAnyHeader();
        }
        else
        {
            policy.WithHeaders(corsOptions.AllowedHeaders);
        }

        if (corsOptions.ExposedHeaders != null && corsOptions.ExposedHeaders.Length > 0)
        {
            policy.WithExposedHeaders(corsOptions.ExposedHeaders);
        }
    });
});

// HttpClient para proxy
builder.Services.AddHttpClient();

var app = builder.Build();

// Configuracion ya validada en InyeccionDependencias.cs al construir los servicios
var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("Aplicacion iniciada correctamente. Todas las configuraciones validadas.");

// Configurar pipeline HTTP
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("PermitirTodo");

// Deshabilitar HTTPS redirection en desarrollo para evitar 307 redirects
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseRouting();

app.UseAuthorization();
app.MapControllers();

await app.RunAsync();
