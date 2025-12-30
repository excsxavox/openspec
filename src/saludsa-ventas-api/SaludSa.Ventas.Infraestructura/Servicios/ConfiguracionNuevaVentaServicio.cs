using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Contratos.NuevaVenta;
using SaludSa.Ventas.Core.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de configuración para nueva venta
/// </summary>
public class ConfiguracionNuevaVentaServicio : IConfiguracionNuevaVentaServicio
{
    private readonly ILogger<ConfiguracionNuevaVentaServicio> _logger;
    private readonly IHostEnvironment _hostEnvironment;
    private readonly JsonSerializerOptions _jsonOptions;

    public ConfiguracionNuevaVentaServicio(
        ILogger<ConfiguracionNuevaVentaServicio> logger,
        IHostEnvironment hostEnvironment)
    {
        _logger = logger;
        _hostEnvironment = hostEnvironment;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    private string ObtenerRutaConfiguracion(string nombreArchivo)
    {
        // Primero intenta desde ContentRootPath (directorio de ejecución)
        var rutaEjecucion = Path.Combine(_hostEnvironment.ContentRootPath, "Configuraciones", "NuevaVenta", nombreArchivo);
        if (File.Exists(rutaEjecucion))
        {
            return rutaEjecucion;
        }

        // Si no existe, intenta desde el directorio de la aplicación (para desarrollo)
        var rutaAplicacion = Path.Combine(AppContext.BaseDirectory, "Configuraciones", "NuevaVenta", nombreArchivo);
        if (File.Exists(rutaAplicacion))
        {
            return rutaAplicacion;
        }

        // Si tampoco existe, intenta desde el directorio del proyecto (último recurso)
        var rutaProyecto = Path.Combine(_hostEnvironment.ContentRootPath, "..", "..", "..", "SaludSa.Ventas.Api", "Configuraciones", "NuevaVenta", nombreArchivo);
        var rutaProyectoNormalizada = Path.GetFullPath(rutaProyecto);
        if (File.Exists(rutaProyectoNormalizada))
        {
            return rutaProyectoNormalizada;
        }

        throw new FileNotFoundException($"No se encontró el archivo de configuración: {nombreArchivo}. Buscado en: {rutaEjecucion}, {rutaAplicacion}, {rutaProyectoNormalizada}");
    }

    public Task<ConsultarClienteConfigRespuesta> ObtenerConfigConsultarClienteAsync()
    {
        _logger.LogInformation("Obteniendo configuración de consultar cliente");

        try
        {
            var rutaArchivo = ObtenerRutaConfiguracion("consultar-cliente.json");
            var jsonContent = File.ReadAllText(rutaArchivo);
            var respuesta = JsonSerializer.Deserialize<ConsultarClienteConfigRespuesta>(jsonContent, _jsonOptions)
                ?? throw new InvalidOperationException("No se pudo deserializar la configuración de consultar cliente");

            return Task.FromResult(respuesta);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar configuración de consultar cliente");
            throw;
        }
    }

    public Task<AgenciaCardConfigRespuesta> ObtenerConfigAgenciaCardAsync()
    {
        _logger.LogInformation("Obteniendo configuración del card de agencia");

        try
        {
            var rutaArchivo = ObtenerRutaConfiguracion("agencia-card.json");
            var jsonContent = File.ReadAllText(rutaArchivo);
            var respuesta = JsonSerializer.Deserialize<AgenciaCardConfigRespuesta>(jsonContent, _jsonOptions)
                ?? throw new InvalidOperationException("No se pudo deserializar la configuración del card de agencia");

            return Task.FromResult(respuesta);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar configuración del card de agencia");
            throw;
        }
    }

    public Task<GruposProductosConfigRespuesta> ObtenerGruposProductosAsync(string tipoCliente)
    {
        _logger.LogInformation("Obteniendo grupos de productos para tipo cliente: {TipoCliente}", tipoCliente);

        try
        {
            var nombreArchivo = tipoCliente.ToLowerInvariant() switch
            {
                "individual" => "grupos-productos-individual.json",
                "vip" => "grupos-productos-vip.json",
                "empresas" => "grupos-productos-empresas.json",
                _ => "grupos-productos-individual.json"
            };

            var rutaArchivo = ObtenerRutaConfiguracion(nombreArchivo);
            var jsonContent = File.ReadAllText(rutaArchivo);
            var respuesta = JsonSerializer.Deserialize<GruposProductosConfigRespuesta>(jsonContent, _jsonOptions)
                ?? throw new InvalidOperationException($"No se pudo deserializar la configuración de grupos de productos para {tipoCliente}");

            // Asegurar que el tipo de cliente coincida
            respuesta = respuesta with { TipoCliente = tipoCliente };

            return Task.FromResult(respuesta);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar grupos de productos para tipo cliente: {TipoCliente}", tipoCliente);
            throw;
        }
    }

    public Task<FormularioDinamicoConfigRespuesta> ObtenerConfigFormularioAsync(string tipo)
    {
        _logger.LogInformation("Obteniendo configuración de formulario: {Tipo}", tipo);

        try
        {
            var nombreArchivo = tipo.ToLowerInvariant() switch
            {
                "datoscontratante" => "formulario-datos-contratante.json",
                "datosbien" => "formulario-datos-bien.json",
                "datosfacturacion" => "formulario-datos-facturacion.json",
                _ => throw new ArgumentException($"Tipo de formulario '{tipo}' no es válido. Tipos válidos: datosContratante, datosBien, datosFacturacion", nameof(tipo))
            };

            var rutaArchivo = ObtenerRutaConfiguracion(nombreArchivo);
            var jsonContent = File.ReadAllText(rutaArchivo);
            var respuesta = JsonSerializer.Deserialize<FormularioDinamicoConfigRespuesta>(jsonContent, _jsonOptions)
                ?? throw new InvalidOperationException($"No se pudo deserializar la configuración del formulario {tipo}");

            return Task.FromResult(respuesta);
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar configuración de formulario: {Tipo}", tipo);
            throw;
        }
    }

    public Task<List<PlanDisponibleRespuesta>> ObtenerPlanesDisponiblesAsync(string tipoCliente)
    {
        _logger.LogInformation("Obteniendo planes disponibles para tipo cliente: {TipoCliente}", tipoCliente);

        try
        {
            var nombreArchivo = tipoCliente.ToLowerInvariant() switch
            {
                "individual" => "planes-disponibles-individual.json",
                "vip" => "planes-disponibles-vip.json",
                "empresas" => "planes-disponibles-empresas.json",
                _ => "planes-disponibles-individual.json"
            };

            var rutaArchivo = ObtenerRutaConfiguracion(nombreArchivo);
            var jsonContent = File.ReadAllText(rutaArchivo);
            var datos = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonContent, _jsonOptions)
                ?? throw new InvalidOperationException($"No se pudo deserializar los planes disponibles para {tipoCliente}");

            // Extraer la lista de planes del objeto JSON
            if (datos.TryGetValue("planes", out var planesObj) && planesObj is JsonElement planesElement)
            {
                var planes = JsonSerializer.Deserialize<List<PlanDisponibleRespuesta>>(planesElement.GetRawText(), _jsonOptions)
                    ?? throw new InvalidOperationException($"No se pudieron deserializar los planes para {tipoCliente}");

                return Task.FromResult(planes);
            }

            throw new InvalidOperationException($"El archivo {nombreArchivo} no contiene la propiedad 'planes'");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar planes disponibles para tipo cliente: {TipoCliente}", tipoCliente);
            throw;
        }
    }

    public Task<List<PlanHogarRespuesta>> ObtenerPlanesHogarAsync(string tipoCliente)
    {
        _logger.LogInformation("Obteniendo planes de hogar para tipo cliente: {TipoCliente}", tipoCliente);

        try
        {
            var rutaArchivo = ObtenerRutaConfiguracion("planes-hogar.json");
            var jsonContent = File.ReadAllText(rutaArchivo);
            var datos = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonContent, _jsonOptions)
                ?? throw new InvalidOperationException("No se pudo deserializar los planes de hogar");

            // Extraer la lista de planes del objeto JSON
            if (datos.TryGetValue("planes", out var planesObj) && planesObj is JsonElement planesElement)
            {
                var planes = JsonSerializer.Deserialize<List<PlanHogarRespuesta>>(planesElement.GetRawText(), _jsonOptions)
                    ?? throw new InvalidOperationException("No se pudieron deserializar los planes de hogar");

                return Task.FromResult(planes);
            }

            throw new InvalidOperationException("El archivo planes-hogar.json no contiene la propiedad 'planes'");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar planes de hogar para tipo cliente: {TipoCliente}", tipoCliente);
            throw;
        }
    }

}
