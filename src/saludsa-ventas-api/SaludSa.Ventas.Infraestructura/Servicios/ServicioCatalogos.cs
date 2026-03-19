using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using Grpc.Core;
using System.Text.Json;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioCatalogos
/// Usa gRPC para todos los catálogos (Redis/Affinity y BD)
/// </summary>
public class ServicioCatalogos : IServicioCatalogos
{
    private const string ClaveLogCodigo = "Codigo";
    private const string ClaveCodigo = "Codigo";
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogSponsorId = "SponsorId";
    private const string CodigoCatalogoEstadosContrato = "ESTADOS_CONTRATO";
    
    private readonly ICatalogosGrpcClient _catalogosGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;
    private static readonly System.Text.Json.JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
    };

    public ServicioCatalogos(
        ICatalogosGrpcClient catalogosGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _catalogosGrpcClient = catalogosGrpcClient;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<CatalogoCompleto?> ObtenerCatalogoCompletoAsync(
        string codigo,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuestaRaw = await _catalogosGrpcClient.ObtenerCatalogoPorCodigoAsync(codigo, idEmpresa: null, cancellationToken);

            if (!respuestaRaw.Exito)
            {
                LogErrorRespuestaNoExitosa(codigo, respuestaRaw.Mensaje ?? string.Empty);
                return null;
            }

            var datos = DeserializarCatalogoCompleto(codigo, respuestaRaw.DatosJson);
            if (datos == null)
            {
                return null;
            }

            return ConstruirCatalogoCompleto(datos);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener catálogo completo",
                ex,
                new Dictionary<string, string> { { ClaveLogCodigo, codigo } });
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<(string Valor, Guid? IdCatalogoDetallePadre)?> ObtenerDetalleCatalogoPorIdAsync(Guid idCatalogoDetalles, CancellationToken cancellationToken = default)
    {
        try
        {
            var respuesta = await _catalogosGrpcClient.ObtenerCatalogoDetallePorIdAsync(idCatalogoDetalles, cancellationToken);
            if (!respuesta.Exito || string.IsNullOrWhiteSpace(respuesta.DatosJson))
            {
                return null;
            }

            var detalle = System.Text.Json.JsonSerializer.Deserialize<SaludSa.Compartido.Grpc.Contratos.CatalogoDetalleDto>(respuesta.DatosJson, JsonOptions);
            if (detalle == null)
            {
                return null;
            }

            return (detalle.Valor ?? string.Empty, detalle.IdCatalogoDetallePadre);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener detalle de catálogo por id",
                ex,
                new Dictionary<string, string> { { "IdCatalogoDetalles", idCatalogoDetalles.ToString() } });
            return null;
        }
    }

    public async Task<string?> ObtenerIdCatalogoDetallePorCodigoVariableAsync(
        string codigoCatalogo,
        string codigoVariable,
        CancellationToken cancellationToken = default)
    {
        var catalogo = await ObtenerCatalogoCompletoAsync(codigoCatalogo, cancellationToken);
        if (catalogo?.Variables == null || string.IsNullOrWhiteSpace(codigoVariable))
        {
            return null;
        }

        var codigoBuscado = codigoVariable.Trim();
        var variable = catalogo.Variables
            .FirstOrDefault(v => v.EstaActiva
                && v.IdCatalogoDetalles.HasValue
                && (string.Equals(v.CodigoVariable?.Trim(), codigoBuscado, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(v.Descripcion?.Trim(), codigoBuscado, StringComparison.OrdinalIgnoreCase)));

        return variable?.IdCatalogoDetalles?.ToString();
    }

    /// <inheritdoc />
    public async Task<int?> ObtenerIdGrupoProductoCatalogoPorCodigoVariableAsync(
        string codigoCatalogo,
        string codigoVariable,
        CancellationToken cancellationToken = default)
    {
        var catalogo = await ObtenerCatalogoCompletoAsync(codigoCatalogo, cancellationToken);
        if (catalogo?.Variables == null || string.IsNullOrWhiteSpace(codigoVariable))
        {
            return null;
        }

        var codigoBuscado = codigoVariable.Trim();
        var variable = catalogo.Variables
            .FirstOrDefault(v => v.EstaActiva
                && (string.Equals(v.CodigoVariable?.Trim(), codigoBuscado, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(v.Descripcion?.Trim(), codigoBuscado, StringComparison.OrdinalIgnoreCase)));

        if (variable == null)
        {
            return null;
        }

        if (IntentarParsearIdGrupo(variable.CodigoAffinity, out var idDesdeAffinity))
        {
            return idDesdeAffinity;
        }

        return IntentarParsearIdGrupo(variable.Descripcion, out var idDesdeDesc) ? idDesdeDesc : null;
    }

    private static bool IntentarParsearIdGrupo(string? texto, out int id)
    {
        id = 0;
        return !string.IsNullOrWhiteSpace(texto) && int.TryParse(texto.Trim(), out id);
    }

    /// <inheritdoc />
    public async Task<string?> ObtenerCodigoVariableParaFiltroAsync(
        string codigoCatalogo,
        string codigoBuscado,
        CancellationToken cancellationToken = default)
    {
        var catalogo = await ObtenerCatalogoCompletoAsync(codigoCatalogo, cancellationToken);
        if (catalogo?.Variables == null || string.IsNullOrWhiteSpace(codigoBuscado))
            return null;

        var buscado = codigoBuscado.Trim();
        var variable = catalogo.Variables
            .FirstOrDefault(v => v.EstaActiva
                && (string.Equals(v.CodigoVariable?.Trim(), buscado, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(v.Descripcion?.Trim(), buscado, StringComparison.OrdinalIgnoreCase)));

        return variable?.CodigoVariable?.Trim();
    }

    /// <inheritdoc />
    public async Task<List<string>> ObtenerValoresEstadoParaFiltroAsync(
        string codigoCatalogo,
        IEnumerable<string> codigosBuscados,
        CancellationToken cancellationToken = default)
    {
        var codigosNormalizados = NormalizarCodigosBuscados(codigosBuscados);
        if (codigosNormalizados.Count == 0)
        {
            return new List<string>();
        }

        var catalogo = await ObtenerCatalogoCompletoAsync(codigoCatalogo, cancellationToken);
        var resultado = ObtenerValoresDesdeCatalogo(catalogo, codigosNormalizados);

        if (resultado.Count == 0)
        {
            AgregarValoresFallbackEstado(codigosNormalizados, resultado);
        }

        return resultado.ToList();
    }

    /// <inheritdoc />
    public async Task<List<string>> ObtenerIdsEstadoContratoPorIdsResumidoAsync(
        IEnumerable<Guid> idsEstadosResumido,
        CancellationToken cancellationToken = default)
    {
        var listaPadres = idsEstadosResumido?.Where(id => id != Guid.Empty).Distinct().ToList() ?? new List<Guid>();
        if (listaPadres.Count == 0)
        {
            return new List<string>();
        }

        try
        {
            var respuesta = await _catalogosGrpcClient.ObtenerCatalogoPorCodigoAsync(
                CodigoCatalogoEstadosContrato,
                idEmpresa: null,
                cancellationToken);

            if (!respuesta.Exito || string.IsNullOrEmpty(respuesta.DatosJson))
            {
                return new List<string>();
            }

            var datos = DeserializarCatalogoCompleto(CodigoCatalogoEstadosContrato, respuesta.DatosJson);
            if (datos?.Detalles == null || datos.Detalles.Count == 0)
            {
                return new List<string>();
            }

            var setPadres = new HashSet<Guid>(listaPadres);
            var idsHijos = datos.Detalles
                .Where(d => d != null && d.Activo && d.IdCatalogoDetallePadre.HasValue && setPadres.Contains(d.IdCatalogoDetallePadre.Value))
                .Select(d => d!.IdCatalogoDetalles.ToString())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            return idsHijos;
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error("Error gRPC al obtener catálogo ESTADOS_CONTRATO para expandir estados resumidos", ex);
            return new List<string>();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error inesperado al obtener IDs de estado contrato por IDs resumidos", ex);
            return new List<string>();
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DetalleEstadoContratoConPadre>> ObtenerDetallesEstadosContratoConPadreAsync(string codigo,
        CancellationToken cancellationToken = default)
    {
        var respuesta = await _catalogosGrpcClient.ObtenerCatalogoPorCodigoAsync(
            codigo,
            idEmpresa: null,
            cancellationToken);

        if (!respuesta.Exito || string.IsNullOrEmpty(respuesta.DatosJson))
            return Array.Empty<DetalleEstadoContratoConPadre>();

        var datos = DeserializarCatalogoCompleto(codigo, respuesta.DatosJson);
        if (datos?.Detalles == null || datos.Detalles.Count == 0)
            return Array.Empty<DetalleEstadoContratoConPadre>();

        return datos.Detalles
            .Where(d => d != null && d.Activo)
            .Select(d => new DetalleEstadoContratoConPadre
            {
                IdCatalogoDetalles = d!.IdCatalogoDetalles,
                Codigo = string.IsNullOrWhiteSpace(d.Codigo) ? null : d.Codigo.Trim(),
                Valor = string.IsNullOrWhiteSpace(d.Valor) ? null : d.Valor.Trim(),
                IdCatalogoDetallePadre = d.IdCatalogoDetallePadre
            })
            .ToList();
    }

    /// <inheritdoc />
    public async Task<DetalleEstadoContratoPorCodigoAffinity?> ObtenerDetalleEstadoContratoPorCodigoAffinityAsync(
        string codigoAffinityValue,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(codigoAffinityValue))
            return null;

        var valorBuscado = codigoAffinityValue.Trim();
        var respuesta = await _catalogosGrpcClient.ObtenerCatalogoPorCodigoAsync(
            CodigoCatalogoEstadosContrato,
            idEmpresa: null,
            cancellationToken);

        if (!respuesta.Exito || string.IsNullOrEmpty(respuesta.DatosJson))
            return null;

        var datos = DeserializarCatalogoCompleto(CodigoCatalogoEstadosContrato, respuesta.DatosJson);
        if (datos?.Detalles == null || datos.Detalles.Count == 0)
            return null;

        var detalle = datos.Detalles
            .FirstOrDefault(d => d != null && d.Activo
                && string.Equals((d.CodigoAffinity ?? string.Empty).Trim(), valorBuscado, StringComparison.OrdinalIgnoreCase));

        if (detalle == null)
            return null;

        return new DetalleEstadoContratoPorCodigoAffinity
        {
            IdCatalogoDetalles = detalle.IdCatalogoDetalles,
            Codigo = string.IsNullOrWhiteSpace(detalle.Codigo) ? null : detalle.Codigo.Trim(),
            Valor = string.IsNullOrWhiteSpace(detalle.Valor) ? null : detalle.Valor.Trim()
        };
    }

    /// <summary>
    /// Normaliza y filtra los códigos buscados eliminando vacíos y duplicados.
    /// </summary>
    private static List<string> NormalizarCodigosBuscados(IEnumerable<string>? codigosBuscados)
    {
        if (codigosBuscados == null)
        {
            return new List<string>();
        }

        return codigosBuscados
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Obtiene valores de estado desde el catálogo resolviendo cada código buscado.
    /// </summary>
    private static HashSet<string> ObtenerValoresDesdeCatalogo(
        CatalogoCompleto? catalogo,
        List<string> codigosNormalizados)
    {
        var resultado = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
        {
            return resultado;
        }

        foreach (var codigoBuscado in codigosNormalizados)
        {
            ResolverYAgregarVariable(catalogo.Variables, codigoBuscado, resultado);
        }

        return resultado;
    }

    /// <summary>
    /// Mapeo de sinónimos de estado cuando el catálogo no los tiene o para búsqueda ampliada.
    /// </summary>
    private static readonly Dictionary<string, string> MapeoAlternativosEstado = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { "ACTIVO", "VIGENTE" },
        { "ACTIVA", "VIGENTE" },
        { "ANULADO", "CANCELADO" }
    };

    private static void ResolverYAgregarVariable(
        List<CatalogoVariable> variables,
        string codigoBuscado,
        HashSet<string> resultado)
    {
        var variable = BuscarVariablePorCodigo(variables, codigoBuscado)
            ?? BuscarVariablePorAlternativo(variables, codigoBuscado);

        if (variable == null)
        {
            return;
        }

        AgregarValoresVariable(variable, resultado);
    }

    private static CatalogoVariable? BuscarVariablePorCodigo(List<CatalogoVariable> variables, string codigoBuscado)
    {
        return variables.FirstOrDefault(v => v.EstaActiva
            && (string.Equals(v.CodigoVariable?.Trim(), codigoBuscado, StringComparison.OrdinalIgnoreCase)
                || string.Equals(v.Descripcion?.Trim(), codigoBuscado, StringComparison.OrdinalIgnoreCase)));
    }

    private static CatalogoVariable? BuscarVariablePorAlternativo(List<CatalogoVariable> variables, string codigoBuscado)
    {
        var codigoUpper = codigoBuscado.ToUpperInvariant();
        if (!MapeoAlternativosEstado.TryGetValue(codigoUpper, out var alternativo))
        {
            return null;
        }

        return variables.FirstOrDefault(v => v.EstaActiva
            && string.Equals(v.CodigoVariable?.Trim(), alternativo, StringComparison.OrdinalIgnoreCase));
    }

    private static void AgregarValoresVariable(CatalogoVariable variable, HashSet<string> resultado)
    {
        var codigo = variable.CodigoVariable?.Trim();
        if (!string.IsNullOrEmpty(codigo))
        {
            resultado.Add(codigo);
        }

        if (variable.IdCatalogoDetalles.HasValue)
        {
            resultado.Add(variable.IdCatalogoDetalles.Value.ToString());
        }
    }

    private static void AgregarValoresFallbackEstado(List<string> codigosSolicitados, HashSet<string> resultado)
    {
        // Ventas.IdCatEstado suele almacenar: VIGENTE, COMPLETADO, CANCELADO, ANULADO, PENDIENTE, etc.
        foreach (var codigo in codigosSolicitados)
        {
            var upper = codigo.ToUpperInvariant();
            resultado.Add(upper);

            if (MapeoAlternativosEstado.TryGetValue(upper, out var alternativo))
            {
                resultado.Add(alternativo);
            }
        }
    }

    private void LogErrorRespuestaNoExitosa(string codigo, string mensaje)
    {
        _loggerEventGrid.Error(
            "Error al obtener catálogo completo vía gRPC",
            null,
            new Dictionary<string, string>
            {
                { ClaveCodigo, codigo },
                { ClaveLogMensaje, mensaje }
            });
    }

    private CatalogoCompletoDto? DeserializarCatalogoCompleto(string codigo, string? datosJson)
    {
        if (string.IsNullOrEmpty(datosJson))
        {
            LogErrorDatosNull(codigo, datosJson);
            return null;
        }

        try
        {
            var datos = System.Text.Json.JsonSerializer.Deserialize<CatalogoCompletoDto>(datosJson, JsonOptions);
            if (datos == null)
            {
                LogErrorDatosNull(codigo, datosJson);
                return null;
            }

            if (datos.Catalogo == null)
            {
                return null;
            }

            return datos;
        }
        catch (System.Text.Json.JsonException ex)
        {
            var jsonPreview = datosJson.Length > 1000 
                ? string.Concat(datosJson.AsSpan(0, 1000), "...") 
                : datosJson;
            _loggerEventGrid.Error(
                "Error al deserializar catálogo completo",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveCodigo, codigo },
                    { "JsonPreview", jsonPreview }
                });
            return null;
        }
    }

    private void LogErrorDatosNull(string codigo, string? datosJson)
    {
        var jsonPreview = datosJson?.Length > 500 
            ? string.Concat(datosJson.AsSpan(0, 500), "...") 
            : datosJson ?? "null";
        _loggerEventGrid.Error(
            "El catálogo completo se obtuvo pero Datos es null después de deserializar",
            null,
            new Dictionary<string, string>
            {
                { ClaveCodigo, codigo },
                { "JsonPreview", jsonPreview }
            });
    }

    private static CatalogoCompleto ConstruirCatalogoCompleto(CatalogoCompletoDto datos)
    {
        return new CatalogoCompleto
        {
            Codigo = datos.Catalogo!.Codigo,
            Variables = datos.Detalles?
                .Where(d => d != null && d.Activo)
                .OrderBy(d => d.Orden)
                .Select(d => new CatalogoVariable
                {
                    CodigoVariable = d.Codigo,
                    IdCatalogoDetalles = d.IdCatalogoDetalles,
                    Descripcion = d.Valor,
                    Orden = d.Orden,
                    EstaActiva = d.Activo,
                    IdCatalogoDetallePadre = d.IdCatalogoDetallePadre,
                    CodigoAffinity = d.CodigoAffinity
                })
                .ToList() ?? new List<CatalogoVariable>()
        };
    }

    private void LogErrorJson(string codigo, JsonException ex)
    {
        _loggerEventGrid.Error(
            "Error al parsear JSON de catálogo completo. JSON recibido puede estar mal formado",
            ex,
            new Dictionary<string, string>
            {
                { ClaveLogCodigo, codigo }
            });
    }

    private void LogErrorOperacion(string codigo, InvalidOperationException ex)
    {
        _loggerEventGrid.Error(
            "Error de operación al obtener catálogo completo",
            ex,
            new Dictionary<string, string>
            {
                { ClaveLogCodigo, codigo },
                { ClaveLogMensaje, ex.Message }
            });
    }

    private void LogErrorGrpc(string codigo, RpcException ex)
    {
        _loggerEventGrid.Error(
            "Error gRPC al obtener catálogo completo",
            ex,
            new Dictionary<string, string>
            {
                { ClaveLogCodigo, codigo },
                { "Status", ex.StatusCode.ToString() },
                { ClaveLogMensaje, ex.Status.Detail ?? string.Empty }
            });
    }

    private void LogErrorInesperado(string codigo, Exception ex)
    {
        _loggerEventGrid.Error(
            "Error inesperado al obtener catálogo completo vía gRPC",
            ex,
            new Dictionary<string, string>
            {
                { ClaveLogCodigo, codigo },
                { "Tipo", ex.GetType().Name },
                { ClaveLogMensaje, ex.Message }
            });
    }

    public async Task<PlanDetalle?> ObtenerPlanPorIdAsync(
        long planId,
        long empresaId,
        int? idProducto = null,
        int? idGrupoProducto = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var planDesdeConPrecios = await IntentarObtenerDesdePlanesConPreciosAsync(
                planId, empresaId, idProducto, idGrupoProducto, cancellationToken);
            if (planDesdeConPrecios != null)
            {
                return planDesdeConPrecios;
            }

            var respuesta = await _catalogosGrpcClient.ObtenerPlanesAsync<PlanAffinityDto>(
                empresaId,
                cancellationToken);

            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
            {
                return null;
            }

            var plan = BuscarPlanEnDatos(respuesta.Datos, planId, idProducto, idGrupoProducto);
            if (plan == null)
            {
                return null;
            }

            var (coberturasLista, coberturasHtml) = ObtenerCoberturasDesdePlanAffinity(plan, planId);
            return CrearPlanDetalleDesdeAffinity(plan, coberturasLista, coberturasHtml);
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error(
                "Error al parsear JSON de planes para empresa",
                ex,
                new Dictionary<string, string>
                {
                    { "EmpresaId", empresaId.ToString() }
                });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener plan para empresa vía gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { "PlanId", planId.ToString() },
                    { "EmpresaId", empresaId.ToString() }
                });
            return null;
        }
    }

    /// <summary>
    /// Intenta obtener el plan desde planes-con-precios cuando se dispone de idProducto e idGrupoProducto.
    /// </summary>
    private async Task<PlanDetalle?> IntentarObtenerDesdePlanesConPreciosAsync(
        long planId,
        long empresaId,
        int? idProducto,
        int? idGrupoProducto,
        CancellationToken cancellationToken)
    {
        if (!idProducto.HasValue || !idGrupoProducto.HasValue)
        {
            return null;
        }

        return await ObtenerPlanDesdePlanesConPreciosAsync(
            planId, empresaId, idProducto.Value, idGrupoProducto.Value, cancellationToken);
    }

    /// <summary>
    /// Busca un plan en la lista de datos por planId y opcionalmente por idProducto e idGrupoProducto.
    /// </summary>
    private static PlanAffinityDto? BuscarPlanEnDatos(
        IReadOnlyList<PlanAffinityDto> datos,
        long planId,
        int? idProducto,
        int? idGrupoProducto)
    {
        var plan = idProducto.HasValue && idGrupoProducto.HasValue
            ? datos.FirstOrDefault(p =>
                p.Id == planId && p.ProductId == idProducto.Value && (p.ProductGroupId ?? 0) == idGrupoProducto.Value)
            : datos.FirstOrDefault(p => p.Id == planId);

        return plan ?? datos.FirstOrDefault(p => p.Id == planId);
    }

    /// <summary>
    /// Extrae coberturas del plan Affinity (string HTML o lista de objetos).
    /// </summary>
    private (List<Cobertura>? CoberturasLista, string? CoberturasHtml) ObtenerCoberturasDesdePlanAffinity(
        PlanAffinityDto plan,
        long planId)
    {
        if (!plan.Coverages.HasValue)
        {
            return (null, null);
        }

        var jsonElement = plan.Coverages.Value;

        if (jsonElement.ValueKind == JsonValueKind.String)
        {
            return (null, jsonElement.GetString());
        }

        if (jsonElement.ValueKind == JsonValueKind.Array)
        {
            var lista = DeserializarCoberturasDesdeJson(jsonElement, planId);
            return (lista, null);
        }

        return (null, null);
    }

    /// <summary>
    /// Deserializa la lista de coberturas desde un JsonElement de tipo Array.
    /// </summary>
    private List<Cobertura> DeserializarCoberturasDesdeJson(JsonElement jsonElement, long planId)
    {
        try
        {
            var coberturasDto = JsonSerializer.Deserialize<List<CoberturaAffinityDto>>(jsonElement.GetRawText());
            return coberturasDto?
                .Select(c => new Cobertura
                {
                    Nombre = c.Name ?? string.Empty,
                    Limite = c.Limit ?? string.Empty,
                    AseguradoCubierto = c.InsuredCovered
                })
                .ToList() ?? new List<Cobertura>();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al deserializar coberturas como lista para plan",
                new Dictionary<string, string>
                {
                    { "PlanId", planId.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return new List<Cobertura>();
        }
    }

    /// <summary>
    /// Crea un PlanDetalle a partir del DTO Affinity y las coberturas ya resueltas.
    /// </summary>
    private static PlanDetalle CrearPlanDetalleDesdeAffinity(
        PlanAffinityDto plan,
        List<Cobertura>? coberturasLista,
        string? coberturasHtml)
    {
        var isContentCovered = plan.IsContentCovered ?? plan.IsContentCoveredWithSpace;
        return new PlanDetalle
        {
            Id = plan.Id,
            Nombre = plan.Name ?? string.Empty,
            Precio = plan.Cost,
            CodigoImagen = plan.ImageCode,
            Coberturas = coberturasLista ?? new List<Cobertura>(),
            HtmlCoberturas = coberturasHtml,
            IsContentCovered = isContentCovered,
            IsStructureCovered = plan.IsStructureCovered
        };
    }

    /// <summary>
    /// Obtiene el plan desde la API planes-con-precios para resolver la variante correcta (Contenido/Estructura/Contenido+Estructura)
    /// usando los 3 identificadores (PlanId, IdProducto, IdGrupoProducto).
    /// </summary>
    private async Task<PlanDetalle?> ObtenerPlanDesdePlanesConPreciosAsync(
        long planId,
        long empresaId,
        int idProducto,
        int idGrupoProducto,
        CancellationToken cancellationToken)
    {
        try
        {
            var respuesta = await _catalogosGrpcClient.ObtenerPlanesConPreciosAsync(
                empresaId,
                new List<long> { idGrupoProducto },
                null,
                null,
                cancellationToken);

            if (!respuesta.Exito || string.IsNullOrWhiteSpace(respuesta.DatosJson))
            {
                return null;
            }

            using var doc = JsonDocument.Parse(respuesta.DatosJson);
            var root = doc.RootElement;

            if (!TryObtenerPlanesAgrupados(root, out var planesAgrupados))
            {
                return null;
            }

            if (planesAgrupados.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            return BuscarPlanDetalleEnPlanesAgrupados(planesAgrupados, planId, idProducto, idGrupoProducto);
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error("Error al parsear JSON de planes-con-precios", ex);
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener plan desde planes-con-precios", ex);
            return null;
        }
    }

    /// <summary>
    /// Intenta obtener el elemento planesAgrupados desde la raíz o desde data (formato gRPC o envuelto).
    /// </summary>
    private static bool TryObtenerPlanesAgrupados(JsonElement root, out JsonElement planesAgrupados)
    {
        planesAgrupados = default;

        if (root.TryGetProperty("planesAgrupados", out planesAgrupados) || root.TryGetProperty("PlanesAgrupados", out planesAgrupados))
        {
            return true;
        }

        if ((root.TryGetProperty("data", out var data) || root.TryGetProperty("Data", out data))
            && (data.TryGetProperty("planesAgrupados", out planesAgrupados) || data.TryGetProperty("PlanesAgrupados", out planesAgrupados)))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Busca en el array de planes agrupados el item que coincide con producto/grupo y contiene el planId.
    /// </summary>
    private static PlanDetalle? BuscarPlanDetalleEnPlanesAgrupados(
        JsonElement planesAgrupados,
        long planId,
        int idProducto,
        int idGrupoProducto)
    {
        foreach (var item in planesAgrupados.EnumerateArray())
        {
            if (!ItemCoincideConProductoYGrupo(item, idProducto, idGrupoProducto))
            {
                continue;
            }

            var (isContent, isStructure, nombrePlan, precio) = BuscarVariantePorPlanId(item, planId);
            if (nombrePlan == null)
            {
                continue;
            }

            return new PlanDetalle
            {
                Id = planId,
                Nombre = nombrePlan,
                Precio = precio,
                CodigoImagen = null,
                Coberturas = new List<Cobertura>(),
                HtmlCoberturas = null,
                IsContentCovered = isContent,
                IsStructureCovered = isStructure
            };
        }

        return null;
    }

    /// <summary>
    /// Indica si el item del JSON tiene grupoProductoId e productoId coincidentes con los dados.
    /// </summary>
    private static bool ItemCoincideConProductoYGrupo(JsonElement item, int idProducto, int idGrupoProducto)
    {
        var gidOk = (item.TryGetProperty("grupoProductoId", out var gidEl) || item.TryGetProperty("GrupoProductoId", out gidEl))
            && gidEl.GetInt64() == idGrupoProducto;
        var pidOk = (item.TryGetProperty("productoId", out var pidEl) || item.TryGetProperty("ProductoId", out pidEl))
            && pidEl.GetInt64() == idProducto;
        return gidOk && pidOk;
    }

    /// <summary>
    /// Busca en variantes (contenido, estructura, contenidoEstructura) x (mensual, anual) el PlanId y devuelve (IsContentCovered, IsStructureCovered, NombrePlan, Precio).
    /// </summary>
    private static (bool IsContentCovered, bool IsStructureCovered, string? NombrePlan, decimal Precio) BuscarVariantePorPlanId(JsonElement planAgrupado, long planId)
    {
        if (!planAgrupado.TryGetProperty("variantes", out var variantes) && !planAgrupado.TryGetProperty("Variantes", out variantes))
            return (false, false, null, 0);

        var variantesBusqueda = new[]
        {
            ("contenido", "Contenido", true, false),
            ("estructura", "Estructura", false, true),
            ("contenidoEstructura", "ContenidoEstructura", true, true)
        };

        foreach (var (nombreCamel, nombrePascal, isContent, isStructure) in variantesBusqueda)
        {
            if (!variantes.TryGetProperty(nombreCamel, out var variante) && !variantes.TryGetProperty(nombrePascal, out variante) || variante.ValueKind == JsonValueKind.Null)
                continue;
            foreach (var (periodCamel, periodPascal) in new[] { ("mensual", "Mensual"), ("anual", "Anual") })
            {
                if (!variante.TryGetProperty(periodCamel, out var detalle) && !variante.TryGetProperty(periodPascal, out detalle) || detalle.ValueKind == JsonValueKind.Null)
                    continue;
                if (!detalle.TryGetProperty("planId", out var planIdEl) && !detalle.TryGetProperty("PlanId", out planIdEl))
                    continue;
                if (planIdEl.GetInt64() != planId)
                    continue;
                var nombre = detalle.TryGetProperty("nombrePlan", out var n) || detalle.TryGetProperty("NombrePlan", out n) ? n.GetString() : null;
                var precio = (detalle.TryGetProperty("precio", out var p) || detalle.TryGetProperty("Precio", out p)) ? p.GetDecimal() : 0m;
                return (isContent, isStructure, nombre ?? string.Empty, precio);
            }
        }

        return (false, false, null, 0);
    }

    public async Task<Dictionary<int, PlanCompletoInfo>> ObtenerPlanesCompletosAsync(
        long sponsorId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuesta = await _catalogosGrpcClient.ObtenerPlanesAsync<PlanCompletoAffinityDto>(
                sponsorId,
                cancellationToken);

            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
            {
                return new Dictionary<int, PlanCompletoInfo>();
            }

            var planesDict = respuesta.Datos
                .Where(p => p.Id > 0)
                .GroupBy(p => (int)p.Id)
                .ToDictionary(
                    g => g.Key,
                    g =>
                    {
                        var plan = g.First();
                        var nombreRaw = plan.Name ?? string.Empty;
                        var nombreCorregido = NormalizarNombrePlanParaListado(nombreRaw);
                        return new PlanCompletoInfo
                        {
                            PlanId = plan.Id,
                            PlanNombre = nombreCorregido,
                            ProductoId = plan.ProductId,
                            ProductoNombre = plan.ProductName,
                            GrupoProductoId = plan.ProductGroupId,
                            GrupoProductoNombre = plan.ProductGroupName,
                            Coverages = plan.Coverages,
                            AssistanceServices = plan.AssistanceServices
                        };
                    });

            return planesDict;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener planes completos vía gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogSponsorId, sponsorId.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return new Dictionary<int, PlanCompletoInfo>();
        }
    }

    /// <summary>
    /// Normaliza el nombre del plan para el listado de ventas: solo ajusta periodicidad (MENSUAL/ANUAL).
    /// No se altera CONTENIDO/ESTRUCTURA: el nombre del catálogo se respeta para mostrar el tipo de cobertura correcto.
    /// </summary>
    /// <param name="nombrePlan">Nombre del plan tal como viene del catálogo.</param>
    /// <returns>Nombre normalizado para mostrar en listados.</returns>
    private static string NormalizarNombrePlanParaListado(string nombrePlan)
    {
        if (string.IsNullOrWhiteSpace(nombrePlan))
            return string.Empty;

        var resultado = nombrePlan;

        // Normalizar periodicidad en el nombre para que MENSUAL y ANUAL se reciban y muestren correctamente
        resultado = resultado
            .Replace("Monthly", "MENSUAL", StringComparison.OrdinalIgnoreCase)
            .Replace("Mensual", "MENSUAL", StringComparison.Ordinal)
            .Replace("mensual", "MENSUAL", StringComparison.Ordinal)
            .Replace("Annual", "ANUAL", StringComparison.OrdinalIgnoreCase)
            .Replace("Anual", "ANUAL", StringComparison.Ordinal)
            .Replace("anual", "ANUAL", StringComparison.Ordinal);

        return resultado;
    }

    public async Task<(Dictionary<Guid, string> NombresZonas, Dictionary<Guid, string> NombresLugares)> ObtenerNombresZonificacionAsync(
        IEnumerable<Guid> idsZonas,
        IEnumerable<Guid> idsLugares,
        long sponsorId,
        CancellationToken cancellationToken = default)
    {
        var nombresZonas = new Dictionary<Guid, string>();
        var nombresLugares = new Dictionary<Guid, string>();

        try
        {
            // Obtener zonificación desde el catálogo vía gRPC
            var respuesta = await _catalogosGrpcClient.ObtenerCatalogoAsync(
                "zonificacion",
                sponsorId,
                cancellationToken);

            if (!respuesta.Exito || string.IsNullOrEmpty(respuesta.DatosJson))
            {
                _loggerEventGrid.Warning("No se pudo obtener zonificación del catálogo", new Dictionary<string, string>
                {
                    { ClaveLogSponsorId, sponsorId.ToString() },
                    { ClaveLogMensaje, respuesta.Mensaje ?? "Sin datos" }
                });
                return (nombresZonas, nombresLugares);
            }

            // Deserializar la respuesta de zonificación
            var zonificaciones = JsonSerializer.Deserialize<List<ZonificacionDto>>(respuesta.DatosJson, JsonOptions);
            
            if (zonificaciones == null || zonificaciones.Count == 0)
            {
                _loggerEventGrid.Warning("Zonificación vacía del catálogo", new Dictionary<string, string>
                {
                    { ClaveLogSponsorId, sponsorId.ToString() }
                });
                return (nombresZonas, nombresLugares);
            }

            // El catálogo de zonificación devuelve IDs numéricos, pero las ventas usan GUIDs
            // Por ahora, no podemos mapear directamente sin conocer la relación
            // Log para debugging
            _loggerEventGrid.Info("Zonificación obtenida del catálogo", new Dictionary<string, string>
            {
                { ClaveLogSponsorId, sponsorId.ToString() },
                { "TotalZonificaciones", zonificaciones.Count.ToString() },
                { "IdsZonasSolicitadas", string.Join(", ", idsZonas.Take(5)) },
                { "IdsLugaresSolicitados", string.Join(", ", idsLugares.Take(5)) }
            });

            // NOTA: Los GUIDs de IdJerarquiaZona e IdLugar en la venta no se pueden mapear
            // directamente a los IDs numéricos del catálogo de zonificación sin una tabla de relación.
            // Se necesita obtener esta información desde el API de usuarios que maneja las jerarquías.
            // Por ahora retornamos diccionarios vacíos.
            
            return (nombresZonas, nombresLugares);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener nombres de zonificación desde catálogo",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogSponsorId, sponsorId.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return (nombresZonas, nombresLugares);
        }
    }

    // DTOs para parsear la respuesta de Affinity
    private sealed class PlanAffinityDto
    {
        [System.Text.Json.Serialization.JsonPropertyName("plan_id")]
        public long Id { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("plan_name")]
        public string? Name { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("price")]
        public decimal Cost { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("image_code")]
        public string? ImageCode { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("coverages")]
        public System.Text.Json.JsonElement? Coverages { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("is_content_covered")]
        public bool? IsContentCovered { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("is_content_covered ")]
        public bool? IsContentCoveredWithSpace { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("is_structure_covered")]
        public bool? IsStructureCovered { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("product_name")]
        public string? ProductName { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("product_id")]
        public int ProductId { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("product_group_id")]
        public int? ProductGroupId { get; set; }
    }

    /// <summary>
    /// DTO extendido para obtener información completa de planes con productos y grupos
    /// </summary>
    private sealed class PlanCompletoAffinityDto
    {
        [System.Text.Json.Serialization.JsonPropertyName("plan_id")]
        public long Id { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("plan_name")]
        public string? Name { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("product_id")]
        public int ProductId { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("product_name")]
        public string? ProductName { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("product_group_id")]
        public int? ProductGroupId { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("product_group_name")]
        public string? ProductGroupName { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("coverages")]
        public string? Coverages { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("assistance_services")]
        public string? AssistanceServices { get; set; }
    }

    /// <summary>
    /// DTO para deserializar la respuesta de zonificación del catálogo
    /// </summary>
    private sealed class ZonificacionDto
    {
        [System.Text.Json.Serialization.JsonPropertyName("id")]
        public int Id { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("name")]
        public string? Name { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("code")]
        public string? Code { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("sponsor_id")]
        public long SponsorId { get; set; }

        // Campos adicionales que pueden venir en la respuesta
        [System.Text.Json.Serialization.JsonPropertyName("hierarchy_code")]
        public string? HierarchyCode { get; set; }
    }

    /// <summary>
    /// DTO para deserialización de coberturas de Affinity
    /// Las propiedades se asignan durante la deserialización JSON y se usan después
    /// </summary>
    private sealed class CoberturaAffinityDto
    {
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad usada por JsonSerializer.Deserialize al deserializar la respuesta de Affinity.")]
        public string? Name { get; private set; }

        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad usada por JsonSerializer.Deserialize al deserializar la respuesta de Affinity.")]
        public string? Limit { get; private set; }

        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad usada por JsonSerializer.Deserialize al deserializar la respuesta de Affinity.")]
        public string? InsuredCovered { get; private set; }
    }
}

