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
    private const string TipoClienteIndividual = "individual";
    private const string TipoClienteEmpresas = "empresas";
    private const string ClaveLogTipoCliente = "TipoCliente";
    private const string TipoFormularioDatosContratante = "datoscontratante";
    private const string TipoFormularioDatosBien = "datosbien";
    private const string TipoFormularioDatosFacturacion = "datosfacturacion";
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
                    ProcesarValidacionesPorTipo(kvp.Value, validaciones);
                }
                else
                {
                    ProcesarCampoFormulario(kvp, campos);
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

    private sealed record OpcionSelectJson(string Value, string Label);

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
                TipoClienteIndividual => TipoClienteIndividual,
                "vip" => "vip",
                TipoClienteEmpresas => TipoClienteEmpresas,
                _ => TipoClienteIndividual
            };

            // Si vip no existe, usar individual como fallback
            var tipoClienteParaBuscar = tipoClienteNormalizado;
            if (tipoClienteNormalizado == "vip" && !datos.TryGetValue("vip", out _))
            {
                tipoClienteParaBuscar = TipoClienteIndividual;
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
                    { ClaveLogTipoCliente, tipoCliente }
                });
            throw;
        }
    }

    private sealed record GruposProductosTipoCliente(
        Dictionary<string, List<AccordionItemJson>>? AccordionItemsByTipoProducto,
        Dictionary<string, string>? DescripcionesPorTipoProducto);

    private sealed record AccordionItemJson(string Id, string Title, string Icon);

    public Task<FormularioDinamicoConfigRespuesta> ObtenerConfigFormularioAsync(string tipo, string tipoCliente = "NATURAL", string? tipoProducto = null)
    {
        try
        {
            var esJuridico = string.Equals(tipoCliente, "JURIDICO", StringComparison.OrdinalIgnoreCase);
            var esProductoPersona = string.Equals(tipoProducto, "PERSONA", StringComparison.OrdinalIgnoreCase);
            
            var nombreArchivo = ObtenerNombreArchivoFormulario(tipo, esJuridico, esProductoPersona);

            var rutaArchivo = ObtenerRutaConfiguracion(nombreArchivo, "formularios");
            var jsonContent = File.ReadAllText(rutaArchivo);
            
            // Los archivos JSON de formularios tienen una estructura específica con "secciones"
            // Retornamos el JSON completo como configuración adicional
            var titulo = ObtenerTituloFormulario(tipo, esJuridico, esProductoPersona);
            var respuesta = new FormularioDinamicoConfigRespuesta
            {
                Tipo = tipo,
                Titulo = titulo,
                Campos = new List<CampoFormulario>(),
                Validaciones = new Dictionary<string, string>(),
                ConfiguracionAdicional = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonContent, _jsonOptions) ?? new Dictionary<string, object>()
            };

            return Task.FromResult(respuesta);
        }
        catch (Exception ex)
        {
            if (ex is ArgumentException)
                throw;
            _loggerEventGrid.Error(
                "Error al cargar configuración de formulario",
                ex,
                new Dictionary<string, string>
                {
                    { "Tipo", tipo },
                    { ClaveLogTipoCliente, tipoCliente },
                    { "TipoProducto", tipoProducto ?? "null" }
                });
            return Task.FromResult(new FormularioDinamicoConfigRespuesta
            {
                Tipo = tipo,
                Titulo = string.Empty,
                Campos = new List<CampoFormulario>(),
                Validaciones = new Dictionary<string, string>(),
                ConfiguracionAdicional = new Dictionary<string, object>()
            });
        }
    }

    /// <summary>
    /// Obtiene el nombre del archivo de configuración según el tipo de formulario, cliente y producto
    /// </summary>
    private static string ObtenerNombreArchivoFormulario(string tipo, bool esJuridico, bool esProductoPersona)
    {
        var tipoNormalizado = tipo.ToLowerInvariant();

        if (tipoNormalizado == TipoFormularioDatosContratante)
        {
            return ObtenerNombreArchivoDatosContratante(esJuridico, esProductoPersona);
        }

        if (tipoNormalizado == TipoFormularioDatosBien)
        {
            return "datos-bien.json";
        }

        if (tipoNormalizado == TipoFormularioDatosFacturacion)
        {
            return esJuridico ? "datos-facturacion-juridico.json" : "datos-facturacion.json";
        }

        throw new ArgumentException($"Tipo de formulario '{tipo}' no es válido. Tipos válidos: datosContratante, datosBien, datosFacturacion", nameof(tipo));
    }

    /// <summary>
    /// Obtiene el nombre del archivo para datos del contratante según el tipo de cliente y producto
    /// </summary>
    private static string ObtenerNombreArchivoDatosContratante(bool esJuridico, bool esProductoPersona)
    {
        if (!esJuridico)
        {
            return "datos-contratante.json";
        }

        // Cliente jurídico con producto PERSONA tiene un formulario simplificado
        return esProductoPersona 
            ? "datos-contratante-juridico-persona.json" 
            : "datos-contratante-juridico.json";
    }

    /// <summary>
    /// Obtiene el título del formulario según el tipo, cliente y producto
    /// </summary>
    private static string ObtenerTituloFormulario(string tipo, bool esJuridico, bool esProductoPersona)
    {
        var tipoNormalizado = tipo.ToLowerInvariant();

        if (tipoNormalizado == TipoFormularioDatosContratante)
        {
            if (esJuridico && esProductoPersona)
            {
                return "Información del Cliente";
            }
            return esJuridico ? "Datos del Contratante (Jurídico)" : "Datos del Contratante";
        }

        if (tipoNormalizado == TipoFormularioDatosBien)
        {
            return "Datos del Bien";
        }

        if (tipoNormalizado == TipoFormularioDatosFacturacion)
        {
            return esJuridico ? "Datos para facturación (Jurídica)" : "Datos para facturación";
        }

        return string.Empty;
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
                TipoClienteIndividual => TipoClienteIndividual,
                "vip" => "vip",
                TipoClienteEmpresas => TipoClienteEmpresas,
                _ => TipoClienteIndividual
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
                    { ClaveLogTipoCliente, tipoCliente }
                });
            throw;
        }
    }

    private sealed record PlanDisponibleJson(string Id, string Nombre, string FormaPago, decimal Valor);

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
                TipoClienteIndividual => TipoClienteIndividual,
                TipoClienteEmpresas => TipoClienteEmpresas,
                _ => TipoClienteIndividual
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
                    { ClaveLogTipoCliente, tipoCliente }
                });
            throw;
        }
    }

    private sealed record PlanHogarJson(string Id, string Nombre, decimal ContenidoEstructura);

    /// <summary>
    /// Procesa las validaciones por tipo desde el JSON
    /// </summary>
    private void ProcesarValidacionesPorTipo(JsonElement validacionesElement, Dictionary<string, string> validaciones)
    {
        if (validacionesElement.ValueKind != JsonValueKind.Object)
            return;

        var validacionesPorTipo = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            validacionesElement.GetRawText(), _jsonOptions);

        if (validacionesPorTipo == null)
            return;

        foreach (var validacionTipo in validacionesPorTipo)
        {
            var validacionDict = JsonSerializer.Deserialize<Dictionary<string, object>>(
                validacionTipo.Value.GetRawText(), _jsonOptions);

            if (validacionDict != null)
            {
                var validacionStr = JsonSerializer.Serialize(validacionDict);
                validaciones[validacionTipo.Key] = validacionStr;
            }
        }
    }

    /// <summary>
    /// Procesa un campo del formulario desde el JSON
    /// </summary>
    private void ProcesarCampoFormulario(KeyValuePair<string, JsonElement> kvp, List<CampoFormulario> campos)
    {
        var campoElement = kvp.Value;
        if (campoElement.ValueKind != JsonValueKind.Object)
            return;

        var show = campoElement.TryGetProperty("show", out var showProp) && showProp.GetBoolean();
        if (!show)
            return;

        var campo = ConstruirCampoFormulario(kvp.Key, campoElement);
        campos.Add(campo);
    }

    /// <summary>
    /// Construye un campo de formulario desde un JsonElement
    /// </summary>
    private CampoFormulario ConstruirCampoFormulario(string nombre, JsonElement campoElement)
    {
        var tipo = ObtenerStringPropiedad(campoElement, "tipo");
        var label = ObtenerStringPropiedad(campoElement, "label");
        var placeholder = ObtenerStringPropiedadOpcional(campoElement, "placeholder");
        var required = campoElement.TryGetProperty("required", out var requiredProp) && requiredProp.GetBoolean();
        var inputType = ObtenerStringPropiedadOpcional(campoElement, "inputType");
        var labelColor = ObtenerStringPropiedadOpcional(campoElement, "labelColor");
        var labelSize = ObtenerStringPropiedadOpcional(campoElement, "labelSize");

        var validators = ExtraerValidators(campoElement);
        var opciones = ExtraerOpciones(campoElement);
        var propiedadesAdicionales = ConstruirPropiedadesAdicionales(inputType, labelColor, labelSize, validators);

        return new CampoFormulario
        {
            Nombre = nombre,
            Tipo = tipo,
            Etiqueta = label,
            Placeholder = placeholder,
            Requerido = required,
            Opciones = opciones,
            PropiedadesAdicionales = propiedadesAdicionales
        };
    }

    /// <summary>
    /// Obtiene una propiedad string del JsonElement
    /// </summary>
    private static string ObtenerStringPropiedad(JsonElement elemento, string propiedad)
    {
        return elemento.TryGetProperty(propiedad, out var prop) ? prop.GetString() ?? string.Empty : string.Empty;
    }

    /// <summary>
    /// Obtiene una propiedad string opcional del JsonElement
    /// </summary>
    private static string? ObtenerStringPropiedadOpcional(JsonElement elemento, string propiedad)
    {
        return elemento.TryGetProperty(propiedad, out var prop) ? prop.GetString() : null;
    }

    /// <summary>
    /// Extrae los validators del JsonElement
    /// </summary>
    private Dictionary<string, object>? ExtraerValidators(JsonElement campoElement)
    {
        if (campoElement.TryGetProperty("validators", out var validatorsProp) &&
            validatorsProp.ValueKind == JsonValueKind.Object)
        {
            return JsonSerializer.Deserialize<Dictionary<string, object>>(validatorsProp.GetRawText(), _jsonOptions);
        }
        return null;
    }

    /// <summary>
    /// Extrae las opciones del JsonElement
    /// </summary>
    private List<OpcionSelect>? ExtraerOpciones(JsonElement campoElement)
    {
        if (campoElement.TryGetProperty("options", out var optionsProp) &&
            optionsProp.ValueKind == JsonValueKind.Array)
        {
            var optionsList = JsonSerializer.Deserialize<List<OpcionSelectJson>>(optionsProp.GetRawText(), _jsonOptions);
            return optionsList?.Select(o => new OpcionSelect
            {
                Valor = o.Value,
                Etiqueta = o.Label,
                Deshabilitado = false
            }).ToList();
        }
        return null;
    }

    /// <summary>
    /// Construye el diccionario de propiedades adicionales
    /// </summary>
    private static Dictionary<string, object> ConstruirPropiedadesAdicionales(
        string? inputType,
        string? labelColor,
        string? labelSize,
        Dictionary<string, object>? validators)
    {
        var propiedadesAdicionales = new Dictionary<string, object>
        {
            ["show"] = true
        };

        if (inputType != null) propiedadesAdicionales["inputType"] = inputType;
        if (labelColor != null) propiedadesAdicionales["labelColor"] = labelColor;
        if (labelSize != null) propiedadesAdicionales["labelSize"] = labelSize;
        if (validators != null) propiedadesAdicionales["validators"] = validators;

        return propiedadesAdicionales;
    }
}
