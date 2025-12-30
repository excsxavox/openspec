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

    private string ObtenerRutaConfiguracion(string nombreArchivo, string? subcarpeta = null)
    {
        var partesRuta = new List<string> { "Configuraciones", "NuevaVenta" };
        if (!string.IsNullOrEmpty(subcarpeta))
        {
            partesRuta.Add(subcarpeta);
        }
        partesRuta.Add(nombreArchivo);

        // Primero intenta desde ContentRootPath (directorio de ejecución)
        var rutaEjecucion = Path.Combine(_hostEnvironment.ContentRootPath, Path.Combine(partesRuta.ToArray()));
        if (File.Exists(rutaEjecucion))
        {
            return rutaEjecucion;
        }

        // Si no existe, intenta desde el directorio de la aplicación (para desarrollo)
        var rutaAplicacion = Path.Combine(AppContext.BaseDirectory, Path.Combine(partesRuta.ToArray()));
        if (File.Exists(rutaAplicacion))
        {
            return rutaAplicacion;
        }

        // Si tampoco existe, intenta desde el directorio del proyecto (último recurso)
        var partesProyecto = new List<string> { _hostEnvironment.ContentRootPath, "..", "..", "..", "SaludSa.Ventas.Api" };
        partesProyecto.AddRange(partesRuta);
        var rutaProyecto = Path.Combine(partesProyecto.ToArray());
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
            var rutaArchivo = ObtenerRutaConfiguracion("consultar-cliente-config.json");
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
            var rutaArchivo = ObtenerRutaConfiguracion("agencia-card-config.json");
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
            var rutaArchivo = ObtenerRutaConfiguracion("grupos-productos.json");
            var jsonContent = File.ReadAllText(rutaArchivo);
            var datos = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(jsonContent, _jsonOptions)
                ?? throw new InvalidOperationException("No se pudo deserializar el archivo grupos-productos.json");

            // Normalizar el tipo de cliente
            var tipoClienteNormalizado = tipoCliente.ToLowerInvariant() switch
            {
                "individual" => "individual",
                "vip" => "vip",
                "empresas" => "empresas",
                _ => "individual"
            };

            // Si vip no existe, usar individual como fallback
            var tipoClienteParaBuscar = tipoClienteNormalizado;
            if (tipoClienteNormalizado == "vip" && !datos.ContainsKey("vip"))
            {
                _logger.LogWarning("No se encontró configuración para tipo cliente 'vip', usando 'individual' como fallback");
                tipoClienteParaBuscar = "individual";
            }

            // Obtener la configuración para el tipo de cliente específico
            if (!datos.TryGetValue(tipoClienteParaBuscar, out var configElement))
            {
                throw new InvalidOperationException($"No se encontró configuración para el tipo de cliente: {tipoClienteParaBuscar}");
            }

            // Deserializar la estructura específica del tipo de cliente
            var configTipoCliente = JsonSerializer.Deserialize<GruposProductosTipoCliente>(configElement.GetRawText(), _jsonOptions)
                ?? throw new InvalidOperationException($"No se pudo deserializar la configuración para {tipoClienteNormalizado}");

            // Mapear a la respuesta esperada (usar el tipoCliente original solicitado, no el fallback)
            var respuesta = new GruposProductosConfigRespuesta
            {
                TipoCliente = tipoClienteNormalizado,
                Grupos = configTipoCliente.GruposProductos?.Select((g, index) => new GrupoProducto
                {
                    Id = g.Id ?? string.Empty,
                    Nombre = g.Nombre ?? string.Empty,
                    Descripcion = g.Descripcion ?? string.Empty,
                    Orden = index,
                    Productos = new List<ProductoGrupo>()
                }).ToList() ?? new List<GrupoProducto>()
            };

            return Task.FromResult(respuesta);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar grupos de productos para tipo cliente: {TipoCliente}", tipoCliente);
            throw;
        }
    }

    private class GruposProductosTipoCliente
    {
        public List<GrupoProductoJson>? GruposProductos { get; set; }
        public Dictionary<string, List<AccordionItemJson>>? AccordionItemsByGrupo { get; set; }
    }

    private class GrupoProductoJson
    {
        public string? Id { get; set; }
        public string? Nombre { get; set; }
        public string? Descripcion { get; set; }
        public string? BadgeLabel { get; set; }
        public string? DefaultAccordionId { get; set; }
    }

    private class AccordionItemJson
    {
        public string? Id { get; set; }
        public string? Title { get; set; }
        public string? Icon { get; set; }
    }

    public Task<FormularioDinamicoConfigRespuesta> ObtenerConfigFormularioAsync(string tipo)
    {
        _logger.LogInformation("Obteniendo configuración de formulario: {Tipo}", tipo);

        try
        {
            var nombreArchivo = tipo.ToLowerInvariant() switch
            {
                "datoscontratante" => "datos-contratante.json",
                "datosbien" => "datos-bien.json",
                "datosfacturacion" => "datos-facturacion.json",
                _ => throw new ArgumentException($"Tipo de formulario '{tipo}' no es válido. Tipos válidos: datosContratante, datosBien, datosFacturacion", nameof(tipo))
            };

            var rutaArchivo = ObtenerRutaConfiguracion(nombreArchivo, "formularios");
            var jsonContent = File.ReadAllText(rutaArchivo);
            
            // Los archivos JSON de formularios tienen una estructura específica con "secciones"
            // Retornamos el JSON completo como configuración adicional
            var jsonDoc = JsonDocument.Parse(jsonContent);
            var respuesta = new FormularioDinamicoConfigRespuesta
            {
                Tipo = tipo,
                Titulo = tipo switch
                {
                    "datoscontratante" => "Datos del Contratante",
                    "datosbien" => "Datos del Bien",
                    "datosfacturacion" => "Datos de Facturación",
                    _ => string.Empty
                },
                Campos = new List<CampoFormulario>(),
                Validaciones = new Dictionary<string, string>(),
                ConfiguracionAdicional = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonContent, _jsonOptions) ?? new Dictionary<string, object>()
            };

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
            var rutaArchivo = ObtenerRutaConfiguracion("planes-disponibles.json");
            var jsonContent = File.ReadAllText(rutaArchivo);
            var datos = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(jsonContent, _jsonOptions)
                ?? throw new InvalidOperationException("No se pudo deserializar el archivo planes-disponibles.json");

            // Normalizar el tipo de cliente
            var tipoClienteNormalizado = tipoCliente.ToLowerInvariant() switch
            {
                "individual" => "individual",
                "vip" => "vip",
                "empresas" => "empresas",
                _ => "individual"
            };

            // Obtener los planes para el tipo de cliente específico
            if (!datos.TryGetValue(tipoClienteNormalizado, out var planesElement))
            {
                throw new InvalidOperationException($"No se encontraron planes para el tipo de cliente: {tipoClienteNormalizado}");
            }

            // Deserializar la lista de planes del JSON
            var planesJson = JsonSerializer.Deserialize<List<PlanDisponibleJson>>(planesElement.GetRawText(), _jsonOptions)
                ?? throw new InvalidOperationException($"No se pudieron deserializar los planes para {tipoClienteNormalizado}");

            // Mapear a la respuesta esperada
            var planes = planesJson.Select(p => new PlanDisponibleRespuesta
            {
                IdPlan = Guid.TryParse(p.Id, out var guid) ? guid : Guid.NewGuid(),
                Nombre = p.Nombre ?? string.Empty,
                Descripcion = string.Empty,
                Precio = p.Valor,
                TipoPlan = p.FormaPago ?? string.Empty,
                EstaActivo = true,
                Caracteristicas = new List<string>()
            }).ToList();

            return Task.FromResult(planes);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar planes disponibles para tipo cliente: {TipoCliente}", tipoCliente);
            throw;
        }
    }

    private class PlanDisponibleJson
    {
        public string? Id { get; set; }
        public string? Nombre { get; set; }
        public string? FormaPago { get; set; }
        public decimal Valor { get; set; }
    }

    public Task<List<PlanHogarRespuesta>> ObtenerPlanesHogarAsync(string tipoCliente)
    {
        _logger.LogInformation("Obteniendo planes de hogar para tipo cliente: {TipoCliente}", tipoCliente);

        try
        {
            var rutaArchivo = ObtenerRutaConfiguracion("planes-hogar.json");
            var jsonContent = File.ReadAllText(rutaArchivo);
            var datos = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(jsonContent, _jsonOptions)
                ?? throw new InvalidOperationException("No se pudo deserializar el archivo planes-hogar.json");

            // Normalizar el tipo de cliente
            var tipoClienteNormalizado = tipoCliente.ToLowerInvariant() switch
            {
                "individual" => "individual",
                "empresas" => "empresas",
                _ => "individual"
            };

            // Obtener los planes para el tipo de cliente específico
            if (!datos.TryGetValue(tipoClienteNormalizado, out var planesElement))
            {
                throw new InvalidOperationException($"No se encontraron planes de hogar para el tipo de cliente: {tipoClienteNormalizado}");
            }

            // Deserializar la lista de planes del JSON
            var planesJson = JsonSerializer.Deserialize<List<PlanHogarJson>>(planesElement.GetRawText(), _jsonOptions)
                ?? throw new InvalidOperationException($"No se pudieron deserializar los planes de hogar para {tipoClienteNormalizado}");

            // Mapear a la respuesta esperada
            var planes = planesJson.Select(p => new PlanHogarRespuesta
            {
                IdPlan = Guid.TryParse(p.Id, out var guid) ? guid : Guid.NewGuid(),
                Nombre = p.Nombre ?? string.Empty,
                Descripcion = string.Empty,
                Precio = p.ContenidoEstructura, // Usar el precio más alto como precio principal
                NumeroPersonas = 0,
                EstaActivo = true,
                Coberturas = new List<string>()
            }).ToList();

            return Task.FromResult(planes);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar planes de hogar para tipo cliente: {TipoCliente}", tipoCliente);
            throw;
        }
    }

    private class PlanHogarJson
    {
        public string? Id { get; set; }
        public string? Nombre { get; set; }
        public decimal Contenido { get; set; }
        public decimal Estructura { get; set; }
        public decimal ContenidoEstructura { get; set; }
    }

}
