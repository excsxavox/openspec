using Microsoft.Extensions.Logging;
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
    private readonly ILogger<ServicioCatalogos>? _logger;
    private static readonly System.Text.Json.JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
    };

    public ServicioCatalogos(
        ICatalogosGrpcClient catalogosGrpcClient,
        ILoggerPort loggerEventGrid,
        ILogger<ServicioCatalogos>? logger = null)
    {
        _catalogosGrpcClient = catalogosGrpcClient;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _logger = logger;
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
        int? idProducto = null,
        int? idGrupoProducto = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Cuando tenemos los 3 IDs, usar planes-con-precios para obtener la variante correcta (Contenido/Estructura/Contenido+Estructura)
            if (idProducto.HasValue && idGrupoProducto.HasValue)
            {
                var planDesdeConPrecios = await ObtenerPlanDesdePlanesConPreciosAsync(
                    planId, empresaId, idProducto.Value, idGrupoProducto.Value, cancellationToken);
                if (planDesdeConPrecios != null)
                {
                    return planDesdeConPrecios;
                }
            }

            // Fallback: catálogo plano "planes" (Redis/gRPC)
            var respuesta = await _catalogosGrpcClient.ObtenerPlanesAsync<PlanAffinityDto>(
                empresaId,
                cancellationToken);

            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
            {
                return null;
            }

            PlanAffinityDto? plan = respuesta.Datos.FirstOrDefault(p =>
                idProducto.HasValue && idGrupoProducto.HasValue
                    ? p.Id == planId && p.ProductId == idProducto.Value && (p.ProductGroupId ?? 0) == idGrupoProducto.Value
                    : p.Id == planId);
            if (plan == null)
            {
                plan = respuesta.Datos.FirstOrDefault(p => p.Id == planId);
            }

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
            // gRPC devuelve ObtenerPlanesConPreciosResponse serializado como raíz (sin wrapper "data")
            JsonElement planesAgrupados;
            if (root.TryGetProperty("planesAgrupados", out planesAgrupados) || root.TryGetProperty("PlanesAgrupados", out planesAgrupados))
            {
                // planesAgrupados en la raíz (respuesta gRPC)
            }
            else if ((root.TryGetProperty("data", out var data) || root.TryGetProperty("Data", out data))
                && (data.TryGetProperty("planesAgrupados", out planesAgrupados) || data.TryGetProperty("PlanesAgrupados", out planesAgrupados)))
            {
                // planesAgrupados dentro de data (por si algún cliente devuelve formato envuelto)
            }
            else
            {
                return null;
            }

            if (planesAgrupados.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var count = 0;
            foreach (var item in planesAgrupados.EnumerateArray())
            {
                var gidOk = (item.TryGetProperty("grupoProductoId", out var gidEl) || item.TryGetProperty("GrupoProductoId", out gidEl)) && gidEl.GetInt64() == idGrupoProducto;
                var pidOk = (item.TryGetProperty("productoId", out var pidEl) || item.TryGetProperty("ProductoId", out pidEl)) && pidEl.GetInt64() == idProducto;
                if (!gidOk || !pidOk)
                    continue;
                count++;
                var (isContent, isStructure, nombrePlan, precio) = BuscarVariantePorPlanId(item, planId);
                if (nombrePlan != null)
                {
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
            }

            return null;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener plan desde planes-con-precios", ex);
            return null;
        }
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

