using System.Text.Json;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Contratos.NuevaVenta;
using SaludSa.Ventas.Core.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de configuración para nueva venta.
/// Obtiene el contenido de los JSON desde disco local o Azure Blob Storage según configuración.
/// </summary>
public class ConfiguracionNuevaVentaServicio : IConfiguracionNuevaVentaServicio
{
    private const string TipoClienteIndividual = "individual";
    private const string TipoClienteEmpresas = "empresas";
    private const string TipoFormularioDatosContratante = "datoscontratante";
    private const string TipoFormularioDatosBien = "datosbien";
    private const string TipoFormularioDatosFacturacion = "datosfacturacion";
    private const string RutaBaseNuevaVenta = "NuevaVenta";
    private readonly ILoggerPort _loggerEventGrid;
    private readonly ILectorContenidoConfiguracion _lector;
    private readonly JsonSerializerOptions _jsonOptions;

    /// <summary>
    /// Inicializa el servicio con el lector de contenido (local o Blob) y el logger.
    /// </summary>
    public ConfiguracionNuevaVentaServicio(
        ILoggerPort loggerEventGrid,
        ILectorContenidoConfiguracion lector)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _lector = lector ?? throw new ArgumentNullException(nameof(lector));
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    private static string RutaRelativa(string nombreArchivo, string? subcarpeta = null)
    {
        return string.IsNullOrEmpty(subcarpeta)
            ? $"{RutaBaseNuevaVenta}/{nombreArchivo}"
            : $"{RutaBaseNuevaVenta}/{subcarpeta}/{nombreArchivo}";
    }

    /// <summary>
    /// Ejecuta una operación asíncrona con logging de excepciones y envoltura en ErrorOperacionException.
    /// </summary>
    private async Task<T> EjecutarConLogAsync<T>(string mensajeError, Func<Task<T>> accion)
    {
        try
        {
            return await accion().ConfigureAwait(false);
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Error(mensajeError, ex);
            throw new ErrorOperacionException(mensajeError, ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(mensajeError, ex);
            throw new ErrorOperacionException(mensajeError, ex);
        }
    }

    /// <summary>
    /// Obtiene el contenido JSON y lo deserializa al tipo indicado.
    /// </summary>
    private async Task<T> ObtenerYDeserializarAsync<T>(string rutaRelativa, string nombreArchivoParaError, string? codigo = null)
    {
        var jsonContent = await _lector.ObtenerContenidoAsync(rutaRelativa, codigo).ConfigureAwait(false);
        return JsonSerializer.Deserialize<T>(jsonContent, _jsonOptions)
            ?? throw new InvalidOperationException($"No se pudo deserializar el archivo {nombreArchivoParaError}");
    }

    /// <summary>
    /// Normaliza el tipo de cliente (individual, vip, empresas). Si incluirVip es false, vip se mapea a individual.
    /// </summary>
    private static string NormalizarTipoCliente(string tipoCliente, bool incluirVip = true)
    {
        var normalizado = tipoCliente.ToLowerInvariant() switch
        {
            TipoClienteIndividual => TipoClienteIndividual,
            "vip" when incluirVip => "vip",
            TipoClienteEmpresas => TipoClienteEmpresas,
            _ => TipoClienteIndividual
        };
        return normalizado;
    }

    public async Task<ConsultarClienteConfigRespuesta> ObtenerConfigConsultarClienteAsync(string? codigo = null)
    {
        return await EjecutarConLogAsync(
            "Error al cargar configuración de consultar cliente",
            async () =>
            {
                var datos = await ObtenerYDeserializarAsync<Dictionary<string, JsonElement>>(
                    RutaRelativa("consultar-cliente-config.json"),
                    "consultar-cliente-config.json",
                    codigo).ConfigureAwait(false);

                var campos = new List<CampoFormulario>();
                var validaciones = new Dictionary<string, string>();

                foreach (var kvp in datos)
                {
                    if (kvp.Key == "validacionesPorTipo")
                        ProcesarValidacionesPorTipo(kvp.Value, validaciones);
                    else
                        ProcesarCampoFormulario(kvp, campos);
                }

                return new ConsultarClienteConfigRespuesta
                {
                    Campos = campos,
                    Validaciones = validaciones
                };
            }).ConfigureAwait(false);
    }

    private sealed record OpcionSelectJson(string Value, string Label);

    public async Task<AgenciaCardConfigRespuesta> ObtenerConfigAgenciaCardAsync(string? codigo = null)
    {
        return await EjecutarConLogAsync(
            "Error al cargar configuración del card de agencia",
            () => ObtenerYDeserializarAsync<AgenciaCardConfigRespuesta>(
                RutaRelativa("agencia-card-config.json"),
                "agencia-card-config.json",
                codigo)).ConfigureAwait(false);
    }

    public async Task<GruposProductosConfigRespuesta> ObtenerGruposProductosAsync(string tipoCliente, string? codigo = null)
    {
        return await EjecutarConLogAsync(
            "Error al cargar grupos de productos para tipo cliente",
            async () =>
            {
                var datos = await ObtenerYDeserializarAsync<Dictionary<string, JsonElement>>(
                    RutaRelativa("grupos-productos.json"),
                    "grupos-productos.json",
                    codigo).ConfigureAwait(false);

                var tipoClienteNormalizado = NormalizarTipoCliente(tipoCliente, incluirVip: true);
                var tipoClienteParaBuscar = tipoClienteNormalizado == "vip" && !datos.TryGetValue("vip", out _)
                    ? TipoClienteIndividual
                    : tipoClienteNormalizado;

                if (!datos.TryGetValue(tipoClienteParaBuscar, out var configElement))
                    throw new InvalidOperationException($"No se encontró configuración para el tipo de cliente: {tipoClienteParaBuscar}");

                var configTipoCliente = JsonSerializer.Deserialize<GruposProductosTipoCliente>(configElement.GetRawText(), _jsonOptions)
                    ?? throw new InvalidOperationException($"No se pudo deserializar la configuración para {tipoClienteNormalizado}");

                var accordionItemsByTipoProducto = ConstruirAccordionItemsPorTipoProducto(configTipoCliente.AccordionItemsByTipoProducto);
                var descripcionesPorTipoProducto = configTipoCliente.DescripcionesPorTipoProducto ?? new Dictionary<string, string>();

                return new GruposProductosConfigRespuesta
                {
                    TipoCliente = tipoClienteNormalizado,
                    Grupos = new List<GrupoProducto>(),
                    AccordionItemsByGrupo = new Dictionary<string, List<AccordionItem>>(),
                    AccordionItemsByTipoProducto = accordionItemsByTipoProducto,
                    DescripcionesPorTipoProducto = descripcionesPorTipoProducto,
                    TarjetasGrupoProducto = configTipoCliente.TarjetasGrupoProducto
                };
            }).ConfigureAwait(false);
    }

    private static Dictionary<string, List<AccordionItem>> ConstruirAccordionItemsPorTipoProducto(
        Dictionary<string, List<AccordionItemJson>>? accordionItemsByTipoProducto)
    {
        var resultado = new Dictionary<string, List<AccordionItem>>();
        if (accordionItemsByTipoProducto == null)
            return resultado;

        foreach (var kvp in accordionItemsByTipoProducto)
        {
            var items = kvp.Value?.Select(item => new AccordionItem
            {
                Id = item.Id ?? string.Empty,
                Title = item.Title ?? string.Empty,
                Icon = item.Icon ?? string.Empty,
                Visible = true
            }).ToList() ?? new List<AccordionItem>();
            resultado[kvp.Key] = items;
        }
        return resultado;
    }

    private sealed record GruposProductosTipoCliente(
        Dictionary<string, List<AccordionItemJson>>? AccordionItemsByTipoProducto,
        Dictionary<string, string>? DescripcionesPorTipoProducto,
        TarjetasGrupoProductoVisibilidadDto? TarjetasGrupoProducto = null);

    private sealed record AccordionItemJson(string Id, string Title, string Icon);

    public async Task<FormularioDinamicoConfigRespuesta> ObtenerConfigFormularioAsync(string tipo, string tipoCliente = "NATURAL", string? tipoProducto = null, string? codigo = null)
    {
        return await EjecutarConLogAsync(
            "Error al cargar configuración de formulario",
            async () =>
            {
                var esJuridico = string.Equals(tipoCliente, "JURIDICO", StringComparison.OrdinalIgnoreCase);
                var esProductoPersona = string.Equals(tipoProducto, "PERSONA", StringComparison.OrdinalIgnoreCase);

                var nombreArchivo = ObtenerNombreArchivoFormulario(tipo, esJuridico, esProductoPersona);
                var jsonContent = await _lector.ObtenerContenidoAsync(
                    RutaRelativa(nombreArchivo, "formularios"),
                    codigo).ConfigureAwait(false);

                var titulo = ObtenerTituloFormulario(tipo, esJuridico, esProductoPersona);
                var configAdicional = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonContent, _jsonOptions)
                    ?? new Dictionary<string, object>();

                return new FormularioDinamicoConfigRespuesta
                {
                    Tipo = tipo,
                    Titulo = titulo,
                    Campos = new List<CampoFormulario>(),
                    Validaciones = new Dictionary<string, string>(),
                    ConfiguracionAdicional = configAdicional
                };
            }).ConfigureAwait(false);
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

    public async Task<List<PlanDisponibleRespuesta>> ObtenerPlanesDisponiblesAsync(string tipoCliente)
    {
        return await EjecutarConLogAsync(
            "Error al cargar planes disponibles para tipo cliente",
            async () =>
            {
                var datos = await ObtenerYDeserializarAsync<Dictionary<string, JsonElement>>(
                    RutaRelativa("planes-disponibles.json"),
                    "planes-disponibles.json").ConfigureAwait(false);

                var tipoClienteNormalizado = NormalizarTipoCliente(tipoCliente, incluirVip: true);
                if (!datos.TryGetValue(tipoClienteNormalizado, out var planesElement))
                    throw new InvalidOperationException($"No se encontraron planes para el tipo de cliente: {tipoClienteNormalizado}");

                var planesJson = JsonSerializer.Deserialize<List<PlanDisponibleJson>>(planesElement.GetRawText(), _jsonOptions)
                    ?? throw new InvalidOperationException($"No se pudieron deserializar los planes para {tipoClienteNormalizado}");

                return planesJson.Select(p => new PlanDisponibleRespuesta
                {
                    IdPlan = Guid.TryParse(p.Id, out var guid) ? guid : Guid.NewGuid(),
                    Nombre = p.Nombre ?? string.Empty,
                    Descripcion = string.Empty,
                    Precio = p.Valor,
                    TipoPlan = p.FormaPago ?? string.Empty,
                    EstaActivo = true,
                    Caracteristicas = new List<string>()
                }).ToList();
            }).ConfigureAwait(false);
    }

    private sealed record PlanDisponibleJson(string Id, string Nombre, string FormaPago, decimal Valor);

    public async Task<List<PlanHogarRespuesta>> ObtenerPlanesHogarAsync(string tipoCliente)
    {
        return await EjecutarConLogAsync(
            "Error al cargar planes de hogar para tipo cliente",
            async () =>
            {
                var datos = await ObtenerYDeserializarAsync<Dictionary<string, JsonElement>>(
                    RutaRelativa("planes-hogar.json"),
                    "planes-hogar.json").ConfigureAwait(false);

                var tipoClienteNormalizado = NormalizarTipoCliente(tipoCliente, incluirVip: false);
                if (!datos.TryGetValue(tipoClienteNormalizado, out var planesElement))
                    throw new InvalidOperationException($"No se encontraron planes de hogar para el tipo de cliente: {tipoClienteNormalizado}");

                var planesJson = JsonSerializer.Deserialize<List<PlanHogarJson>>(planesElement.GetRawText(), _jsonOptions)
                    ?? throw new InvalidOperationException($"No se pudieron deserializar los planes de hogar para {tipoClienteNormalizado}");

                return planesJson.Select(p => new PlanHogarRespuesta
                {
                    IdPlan = Guid.TryParse(p.Id, out var guid) ? guid : Guid.NewGuid(),
                    Nombre = p.Nombre ?? string.Empty,
                    Descripcion = string.Empty,
                    Precio = p.ContenidoEstructura,
                    NumeroPersonas = 0,
                    EstaActivo = true,
                    Coberturas = new List<string>()
                }).ToList();
            }).ConfigureAwait(false);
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
