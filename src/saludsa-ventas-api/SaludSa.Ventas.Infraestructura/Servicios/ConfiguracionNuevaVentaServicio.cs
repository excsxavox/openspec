using System.Text.Json;
using Microsoft.Extensions.Hosting;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Contratos.NuevaVenta;
using SaludSa.Ventas.Core.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de configuración para nueva venta
/// </summary>
public class ConfiguracionNuevaVentaServicio : IConfiguracionNuevaVentaServicio
{
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IHostEnvironment _hostEnvironment;
    private readonly JsonSerializerOptions _jsonOptions;

    public ConfiguracionNuevaVentaServicio(
        ILoggerPort loggerEventGrid,
        IHostEnvironment hostEnvironment)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
        try
        {
            var rutaArchivo = ObtenerRutaConfiguracion("consultar-cliente-config.json");
            var jsonContent = File.ReadAllText(rutaArchivo);
            var datos = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(jsonContent, _jsonOptions)
                ?? throw new InvalidOperationException("No se pudo deserializar el archivo consultar-cliente-config.json");

            var campos = new List<CampoFormulario>();
            var validaciones = new Dictionary<string, string>();

            // Procesar cada campo del JSON
            foreach (var kvp in datos)
            {
                if (kvp.Key == "validacionesPorTipo")
                {
                    // Procesar validaciones por tipo
                    if (kvp.Value.ValueKind == JsonValueKind.Object)
                    {
                        var validacionesPorTipo = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(kvp.Value.GetRawText(), _jsonOptions);
                        if (validacionesPorTipo != null)
                        {
                            foreach (var validacionTipo in validacionesPorTipo)
                            {
                                // Convertir el JsonElement a Dictionary<string, object>
                                var validacionDict = JsonSerializer.Deserialize<Dictionary<string, object>>(validacionTipo.Value.GetRawText(), _jsonOptions);
                                if (validacionDict != null)
                                {
                                    var validacionStr = JsonSerializer.Serialize(validacionDict);
                                    validaciones[validacionTipo.Key] = validacionStr;
                                }
                            }
                        }
                    }
                }
                else
                {
                    // Procesar campo del formulario - leer propiedades directamente del JsonElement
                    var campoElement = kvp.Value;
                    if (campoElement.ValueKind == JsonValueKind.Object)
                    {
                        var show = campoElement.TryGetProperty("show", out var showProp) && showProp.GetBoolean();
                        
                        if (show)
                        {
                            var tipo = campoElement.TryGetProperty("tipo", out var tipoProp) ? tipoProp.GetString() ?? string.Empty : string.Empty;
                            var label = campoElement.TryGetProperty("label", out var labelProp) ? labelProp.GetString() ?? string.Empty : string.Empty;
                            var placeholder = campoElement.TryGetProperty("placeholder", out var placeholderProp) ? placeholderProp.GetString() : null;
                            var required = campoElement.TryGetProperty("required", out var requiredProp) && requiredProp.GetBoolean();
                            var inputType = campoElement.TryGetProperty("inputType", out var inputTypeProp) ? inputTypeProp.GetString() : null;
                            var labelColor = campoElement.TryGetProperty("labelColor", out var labelColorProp) ? labelColorProp.GetString() : null;
                            var labelSize = campoElement.TryGetProperty("labelSize", out var labelSizeProp) ? labelSizeProp.GetString() : null;
                            
                            // Leer validators
                            Dictionary<string, object>? validators = null;
                            if (campoElement.TryGetProperty("validators", out var validatorsProp) && validatorsProp.ValueKind == JsonValueKind.Object)
                            {
                                validators = JsonSerializer.Deserialize<Dictionary<string, object>>(validatorsProp.GetRawText(), _jsonOptions);
                            }
                            
                            // Leer options
                            List<OpcionSelect>? opciones = null;
                            if (campoElement.TryGetProperty("options", out var optionsProp) && optionsProp.ValueKind == JsonValueKind.Array)
                            {
                                var optionsList = JsonSerializer.Deserialize<List<OpcionSelectJson>>(optionsProp.GetRawText(), _jsonOptions);
                                opciones = optionsList?.Select(o => new OpcionSelect
                                {
                                    Valor = o.Value ?? string.Empty,
                                    Etiqueta = o.Label ?? string.Empty,
                                    Deshabilitado = false
                                }).ToList();
                            }
                            
                            var propiedadesAdicionales = new Dictionary<string, object>();
                            if (inputType != null) propiedadesAdicionales["inputType"] = inputType;
                            if (labelColor != null) propiedadesAdicionales["labelColor"] = labelColor;
                            if (labelSize != null) propiedadesAdicionales["labelSize"] = labelSize;
                            if (validators != null) propiedadesAdicionales["validators"] = validators;
                            propiedadesAdicionales["show"] = show;
                            
                            var campo = new CampoFormulario
                            {
                                Nombre = kvp.Key,
                                Etiqueta = label,
                                Tipo = tipo,
                                Requerido = required,
                                Placeholder = placeholder,
                                Opciones = opciones,
                                PropiedadesAdicionales = propiedadesAdicionales
                            };
                            campos.Add(campo);
                        }
                    }
                }
            }

            var respuesta = new ConsultarClienteConfigRespuesta
            {
                Campos = campos,
                Validaciones = validaciones
            };

            return Task.FromResult(respuesta);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al cargar configuración de consultar cliente",
                ex,
                new Dictionary<string, string>());
            throw;
        }
    }

    private sealed class CampoFormularioJson
    {
        public string? Tipo { get; set; }
        public bool Show { get; set; }
        public string? Label { get; set; }
        public string? Placeholder { get; set; }
        public bool Required { get; set; }
        public string? InputType { get; set; }
        public string? LabelColor { get; set; }
        public string? LabelSize { get; set; }
        public Dictionary<string, object>? Validators { get; set; }
        public List<OpcionSelectJson>? Options { get; set; }
    }

    private sealed class OpcionSelectJson
    {
        public string? Value { get; set; }
        public string? Label { get; set; }
    }

    public Task<AgenciaCardConfigRespuesta> ObtenerConfigAgenciaCardAsync()
    {
        try
        {
            var rutaArchivo = ObtenerRutaConfiguracion("agencia-card-config.json");
            var jsonContent = File.ReadAllText(rutaArchivo);
            
            // Deserializar directamente al DTO específico
            var respuesta = JsonSerializer.Deserialize<AgenciaCardConfigRespuesta>(jsonContent, _jsonOptions)
                ?? throw new InvalidOperationException("No se pudo deserializar el archivo agencia-card-config.json");

            return Task.FromResult(respuesta);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al cargar configuración del card de agencia",
                ex,
                new Dictionary<string, string>());
            throw;
        }
    }

    public Task<GruposProductosConfigRespuesta> ObtenerGruposProductosAsync(string tipoCliente)
    {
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
            if (tipoClienteNormalizado == "vip" && !datos.TryGetValue("vip", out _))
            {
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

            // Los grupos ahora vienen vacíos - se obtienen desde el API de catálogos en el frontend
            var grupos = new List<GrupoProducto>();

            // Mapear accordion items por tipo de producto (PERSONA, BIENES)
            var accordionItemsByTipoProducto = new Dictionary<string, List<AccordionItem>>();
            if (configTipoCliente.AccordionItemsByTipoProducto != null)
            {
                foreach (var kvp in configTipoCliente.AccordionItemsByTipoProducto)
                {
                    var accordionItems = kvp.Value?.Select(item => new AccordionItem
                    {
                        Id = item.Id ?? string.Empty,
                        Title = item.Title ?? string.Empty,
                        Icon = item.Icon ?? string.Empty,
                        Visible = true // Por defecto visible
                    }).ToList() ?? new List<AccordionItem>();
                    
                    accordionItemsByTipoProducto[kvp.Key] = accordionItems;
                }
            }

            // Mapear descripciones por tipo de producto
            var descripcionesPorTipoProducto = configTipoCliente.DescripcionesPorTipoProducto ?? new Dictionary<string, string>();

            // Mapear a la respuesta esperada (usar el tipoCliente original solicitado, no el fallback)
            var respuesta = new GruposProductosConfigRespuesta
            {
                TipoCliente = tipoClienteNormalizado,
                Grupos = grupos,
                AccordionItemsByGrupo = new Dictionary<string, List<AccordionItem>>(), // Vacío - se llenará en el frontend
                AccordionItemsByTipoProducto = accordionItemsByTipoProducto,
                DescripcionesPorTipoProducto = descripcionesPorTipoProducto
            };

            return Task.FromResult(respuesta);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al cargar grupos de productos para tipo cliente",
                ex,
                new Dictionary<string, string>
                {
                    { "TipoCliente", tipoCliente }
                });
            throw;
        }
    }

    private sealed class GruposProductosTipoCliente
    {
        public List<GrupoProductoJson>? GruposProductos { get; set; }
        public Dictionary<string, List<AccordionItemJson>>? AccordionItemsByTipoProducto { get; set; }
        public Dictionary<string, string>? DescripcionesPorTipoProducto { get; set; }
    }

    private sealed class GrupoProductoJson
    {
        public string? Id { get; set; }
        public string? Nombre { get; set; }
        public string? Descripcion { get; set; }
        public string? BadgeLabel { get; set; }
        public string? DefaultAccordionId { get; set; }
    }

    private sealed class AccordionItemJson
    {
        public string? Id { get; set; }
        public string? Title { get; set; }
        public string? Icon { get; set; }
    }

    public Task<FormularioDinamicoConfigRespuesta> ObtenerConfigFormularioAsync(string tipo, string tipoCliente = "NATURAL")
    {
        try
        {
            var esJuridico = tipoCliente.ToUpperInvariant() == "JURIDICO";
            
            var nombreArchivo = tipo.ToLowerInvariant() switch
            {
                "datoscontratante" => esJuridico ? "datos-contratante-juridico.json" : "datos-contratante.json",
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
                    "datoscontratante" => esJuridico ? "Datos del Contratante (Jurídico)" : "Datos del Contratante",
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
            _loggerEventGrid.Error(
                "Error al cargar configuración de formulario",
                ex,
                new Dictionary<string, string>
                {
                    { "Tipo", tipo }
                });
            throw;
        }
    }

    public Task<List<PlanDisponibleRespuesta>> ObtenerPlanesDisponiblesAsync(string tipoCliente)
    {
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
            _loggerEventGrid.Error(
                "Error al cargar planes disponibles para tipo cliente",
                ex,
                new Dictionary<string, string>
                {
                    { "TipoCliente", tipoCliente }
                });
            throw;
        }
    }

    private sealed class PlanDisponibleJson
    {
        public string? Id { get; set; }
        public string? Nombre { get; set; }
        public string? FormaPago { get; set; }
        public decimal Valor { get; set; }
    }

    public Task<List<PlanHogarRespuesta>> ObtenerPlanesHogarAsync(string tipoCliente)
    {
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
            _loggerEventGrid.Error(
                "Error al cargar planes de hogar para tipo cliente",
                ex,
                new Dictionary<string, string>
                {
                    { "TipoCliente", tipoCliente }
                });
            throw;
        }
    }

    private sealed class PlanHogarJson
    {
        public string? Id { get; set; }
        public string? Nombre { get; set; }
        public decimal Contenido { get; set; }
        public decimal Estructura { get; set; }
        public decimal ContenidoEstructura { get; set; }
    }

}
