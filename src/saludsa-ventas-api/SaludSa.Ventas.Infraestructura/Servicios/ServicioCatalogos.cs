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
        catch (JsonException ex)
        {
            LogErrorJson(codigo, ex);
            return null;
        }
        catch (InvalidOperationException ex)
        {
            LogErrorOperacion(codigo, ex);
            return null;
        }
        catch (RpcException ex)
        {
            LogErrorGrpc(codigo, ex);
            return null;
        }
        catch (Exception ex)
        {
            LogErrorInesperado(codigo, ex);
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
    private static readonly IReadOnlyDictionary<string, string> MapeoAlternativosEstado = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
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
                    EstaActiva = d.Activo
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
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener el catálogo de planes desde Redis vía gRPC
            // Nota: empresaId se usa como sponsorId para obtener los planes
            var respuesta = await _catalogosGrpcClient.ObtenerPlanesAsync<PlanAffinityDto>(
                empresaId, // Este es el sponsorId según el endpoint /api/catalogos/v1/catalogo/planes?idSponsor=9
                cancellationToken);

            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
            {
                return null;
            }

            // Buscar el plan específico
            var plan = respuesta.Datos.FirstOrDefault(p => p.Id == planId);
            
            if (plan == null)
            {
                return null;
            }

            // Procesar coberturas: pueden venir como string HTML o como lista de objetos
            List<Cobertura>? coberturasLista = null;
            string? coberturasHtml = null;

            if (plan.Coverages.HasValue)
            {
                var jsonElement = plan.Coverages.Value;
                
                if (jsonElement.ValueKind == JsonValueKind.String)
                {
                    // Es un string HTML
                    coberturasHtml = jsonElement.GetString();
                }
                else if (jsonElement.ValueKind == JsonValueKind.Array)
                {
                    // Es una lista de objetos
                    try
                    {
                        var coberturasDto = JsonSerializer.Deserialize<List<CoberturaAffinityDto>>(jsonElement.GetRawText());
                        coberturasLista = coberturasDto?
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
                    }
                }
            }

            // Obtener is_content_covered (puede venir con o sin espacio)
            var isContentCovered = plan.IsContentCovered ?? plan.IsContentCoveredWithSpace;
            
            // Mapear al modelo del dominio
            var planDetalle = new PlanDetalle
            {
                Id = plan.Id,
                Nombre = plan.Name ?? string.Empty,
                Precio = plan.Cost,
                CodigoImagen = plan.ImageCode,
                Coberturas = coberturasLista ?? new List<Cobertura>(),
                HtmlCoberturas = coberturasHtml, // Agregar HTML de coberturas si existe
                IsContentCovered = isContentCovered,
                IsStructureCovered = plan.IsStructureCovered
            };

            return planDetalle;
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
                            GrupoProductoNombre = plan.ProductGroupName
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
    /// Corrige el nombre del plan para el listado de ventas: reemplaza CONTENIDO por ESTRUCTURA
    /// cuando el catálogo envía el nombre incorrecto, y normaliza MENSUAL/ANUAL para consistencia.
    /// </summary>
    /// <param name="nombrePlan">Nombre del plan tal como viene del catálogo.</param>
    /// <returns>Nombre corregido para mostrar en listados.</returns>
    private static string NormalizarNombrePlanParaListado(string nombrePlan)
    {
        if (string.IsNullOrWhiteSpace(nombrePlan))
            return string.Empty;

        var resultado = nombrePlan;

        // Corregir nombre: cuando el catálogo envía "CONTENIDO" pero el plan es de tipo estructura
        resultado = resultado
            .Replace("CONTENIDO", "ESTRUCTURA", StringComparison.Ordinal)
            .Replace("Contenido", "ESTRUCTURA", StringComparison.Ordinal)
            .Replace("contenido", "ESTRUCTURA", StringComparison.Ordinal);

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
        
        // Coverages puede venir como string HTML o como lista de objetos
        // Usar JsonElement para manejar ambos casos dinámicamente
        [System.Text.Json.Serialization.JsonPropertyName("coverages")]
        public System.Text.Json.JsonElement? Coverages { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("is_content_covered")]
        public bool? IsContentCovered { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("is_content_covered ")] // Nota: La API puede tener un espacio extra
        public bool? IsContentCoveredWithSpace { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("is_structure_covered")]
        public bool? IsStructureCovered { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("product_name")]
        public string? ProductName { get; set; }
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

