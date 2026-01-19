using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Infraestructura;
using SaludSa.Ventas.Infraestructura.DbContext;
using SaludSa.Ventas.Core;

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

static void ConfigurarDbContext(WebApplicationBuilder builder)
{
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
}

static void ValidarOpcionesCors(CorsOptions corsOptions)
{
    if (corsOptions.AllowedOrigins == null || corsOptions.AllowedOrigins.Length == 0)
    {
        throw new InvalidOperationException($"'{CorsOptions.SectionName}:AllowedOrigins' debe estar configurado con al menos un origen permitido");
    }

    if (corsOptions.AllowedMethods == null || corsOptions.AllowedMethods.Length == 0)
    {
        throw new InvalidOperationException($"'{CorsOptions.SectionName}:AllowedMethods' debe estar configurado con al menos un método permitido");
    }

    if (corsOptions.AllowedHeaders == null || corsOptions.AllowedHeaders.Length == 0)
    {
        throw new InvalidOperationException($"'{CorsOptions.SectionName}:AllowedHeaders' debe estar configurado con al menos una cabecera permitida");
    }
}

static void ConfigurarCors(WebApplicationBuilder builder)
{
    builder.Services.AddCors(options =>
    {
        var corsOptions = builder.Configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>() 
            ?? throw new InvalidOperationException($"La sección '{CorsOptions.SectionName}' no está configurada en appsettings.json");
        
        ValidarOpcionesCors(corsOptions);
        
        options.AddPolicy("PermitirTodo", policy =>
        {
            policy.WithOrigins(corsOptions.AllowedOrigins)
                  .WithMethods(corsOptions.AllowedMethods)
                  .WithHeaders(corsOptions.AllowedHeaders);

            if (corsOptions.ExposedHeaders != null && corsOptions.ExposedHeaders.Length > 0)
            {
                policy.WithExposedHeaders(corsOptions.ExposedHeaders);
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

ConfigurarDbContext(builder);


// Capas de la aplicación
builder.Services.AgregarInfraestructuraCompartida(builder.Configuration);
builder.Services.AgregarNucleoVentas();
builder.Services.AgregarInfraestructuraVentas(builder.Configuration);

// Logging y Auditoría con Event Grid
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Ventas.Api";
builder.Services.AgregarLoggingEventGrid(builder.Configuration, servicioOrigen);

// CORS (configurado desde appsettings)
ConfigurarCors(builder);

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
