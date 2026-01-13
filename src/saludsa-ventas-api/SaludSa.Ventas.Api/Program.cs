using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Infraestructura;
using SaludSa.Ventas.Infraestructura.DbContext;
using SaludSa.Ventas.Nucleo;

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
builder.Services.AddControllers(options =>
{
    // Permitir body en GET requests para consultas complejas
    options.AllowEmptyInputInBodyModelBinding = true;
})
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        // Configurar InvalidModelStateResponseFactory para convertir errores de validación a RespuestaApi
        options.InvalidModelStateResponseFactory = context =>
        {
            var errores = new List<string>();
            
            foreach (var modelError in context.ModelState)
            {
                var campo = string.IsNullOrEmpty(modelError.Key) ? "Request" : modelError.Key;
                
                foreach (var error in modelError.Value.Errors)
                {
                    var mensajeError = string.IsNullOrEmpty(error.ErrorMessage) 
                        ? error.Exception?.Message ?? "Error de validación" 
                        : error.ErrorMessage;
                    
                    errores.Add($"{campo}: {mensajeError}");
                }
            }

            var respuesta = RespuestaApi.Error(
                400,
                "Error de validación",
                errores.Any() ? errores : new List<string> { "El request no es válido" }
            );

            return new BadRequestObjectResult(respuesta);
        };
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SaludSa Ventas API",
        Version = "v1",
        Description = "API para gestión de ventas y clientes"
    });

    // Incluir comentarios XML si están disponibles
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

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

// CORS - Configurar orígenes permitidos
var origenesCorsPermitidos = builder.Configuration.GetSection("CORS:OrigenesPermitidos").Get<string[]>() 
    ?? new[] { "*" }; // Por defecto permitir todos en desarrollo

builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirTodo", policy =>
    {
        if (origenesCorsPermitidos.Length == 1 && origenesCorsPermitidos[0] == "*")
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        }
        else
        {
            policy.WithOrigins(origenesCorsPermitidos)
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials();
        }
    });
});

var app = builder.Build();

// Configuracion ya validada en InyeccionDependencias.cs al construir los servicios
var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("Aplicacion iniciada correctamente. Todas las configuraciones validadas.");

// Configurar pipeline HTTP
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "SaludSa Ventas API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseCors("PermitirTodo");

// Deshabilitar HTTPS redirection en desarrollo para evitar 307 redirects
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthorization();
app.MapControllers();

app.Run();
