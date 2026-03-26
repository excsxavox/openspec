using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;
using System.Collections.Generic;
using System.Text.Json;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener catálogos dinámicos desde Redis/Affinity
/// </summary>
public class ObtenerCatalogoDinamicoCasoDeUso : IObtenerCatalogoDinamicoCasoDeUso
{
    private readonly IServicioCache _cache;
    private readonly IServicioAffinityCliente _affinityCliente;
    private readonly ITransformadorParametrosServicio _transformadorParametros;
    private readonly IConstruccionClaveCacheServicio _construccionClaveCache;
    private readonly Dictionary<string, CatalogoConfig> _catalogosConfig;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerCatalogoDinamicoCasoDeUso(
        IServicioCache cache,
        IServicioAffinityCliente affinityCliente,
        ITransformadorParametrosServicio transformadorParametros,
        IConstruccionClaveCacheServicio construccionClaveCache,
        IOptions<AffinityEndpointsOptions> catalogosOptions,
        ILoggerPort loggerEventGrid)
    {
        _cache = cache;
        _affinityCliente = affinityCliente;
        _transformadorParametros = transformadorParametros;
        _construccionClaveCache = construccionClaveCache;
        _catalogosConfig = catalogosOptions.Value.Catalogos;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<ObtenerCatalogoDinamicoResultado> EjecutarAsync(
        ObtenerCatalogoDinamicoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validar configuración del catálogo
            var validacionConfig = ValidarConfiguracionCatalogo(request.TipoCatalogo);
            if (validacionConfig != null)
                return validacionConfig;

            var config = _catalogosConfig[request.TipoCatalogo];

            // Preparar parámetros y clave de Redis
            var parametrosTransformados = _transformadorParametros.Transformar(request.Parametros, config);
            var claveRedis = _construccionClaveCache.Construir(request.TipoCatalogo, parametrosTransformados);

            // Obtener datos desde Redis o Affinity
            var jsonRaw = await ObtenerDatosDesdeCacheOAffinityAsync(
                request.TipoCatalogo, parametrosTransformados, claveRedis, cancellationToken);
            
            if (jsonRaw == null)
                return CrearResultadoSinResultados(request.ClassificationId);

            // Procesar y filtrar datos
            var resultadoProcesamiento = await ProcesarYFiltrarDatosAsync(
                jsonRaw, config, request.TipoCatalogo, request.ClassificationId, (request.SoloActivos ?? true));
            
            return resultadoProcesamiento ?? CrearResultadoSinResultados(request.ClassificationId);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener catálogo",
                ex,
                new Dictionary<string, string> { { "TipoCatalogo", request.TipoCatalogo } });
            return CrearResultadoErrorInterno(ex.Message);
        }
    }

    private ObtenerCatalogoDinamicoResultado? ValidarConfiguracionCatalogo(string tipoCatalogo)
    {
        if (!_catalogosConfig.TryGetValue(tipoCatalogo, out _))
        {
            return new ObtenerCatalogoDinamicoResultado(
                Exitoso: false,
                Mensaje: $"Tipo de catálogo no válido: {tipoCatalogo}",
                CodigoError: "CATALOGO_NO_CONFIGURADO",
                CodigoHttp: 400,
                Errores: new List<string> { $"Los catálogos configurados son: {string.Join(", ", _catalogosConfig.Keys)}" }
            );
        }
        return null;
    }

    private async Task<string?> ObtenerDatosDesdeCacheOAffinityAsync(
        string tipoCatalogo,
        Dictionary<string, string> parametrosTransformados,
        string claveRedis,
        CancellationToken cancellationToken)
    {
        var jsonRaw = await _cache.ObtenerRawAsync(claveRedis, cancellationToken);
        var redisTieneDatos = !string.IsNullOrEmpty(jsonRaw);
        var redisTieneArrayVacio = redisTieneDatos && (jsonRaw!.Trim() == "[]" || jsonRaw.Trim() == "null");

        if (redisTieneArrayVacio)
        {
            _loggerEventGrid.Warning(
                "Redis contiene array vacío. Retornando 'No se encontraron resultados' sin consultar Affinity",
                new Dictionary<string, string> { { "Catalogo", tipoCatalogo } });
            return null;
        }

        if (!redisTieneDatos)
        {
            var (resultadoAffinity, jsonRawAffinity) = await ObtenerDesdeAffinityYGuardarEnCacheAsync(
                tipoCatalogo, parametrosTransformados, claveRedis, cancellationToken);
            
            if (resultadoAffinity != null)
                return null; // Error al obtener desde Affinity
            
            jsonRaw = jsonRawAffinity ?? await _cache.ObtenerRawAsync(claveRedis, cancellationToken);
        }

        return jsonRaw;
    }

    private async Task<ObtenerCatalogoDinamicoResultado?> ProcesarYFiltrarDatosAsync(
        string? jsonRaw,
        CatalogoConfig config,
        string tipoCatalogo,
        long? classificationId,
        bool soloActivos)
    {
        if (string.IsNullOrEmpty(jsonRaw))
        {
            return new ObtenerCatalogoDinamicoResultado(
                Exitoso: false,
                Mensaje: "Error al procesar datos desde caché",
                CodigoError: "ERROR_DESERIALIZACION",
                CodigoHttp: 500
            );
        }

        var (datos, elementoJson) = ParsearJsonConHierarchyCode(jsonRaw, config, tipoCatalogo);

        if (datos == null)
        {
            return new ObtenerCatalogoDinamicoResultado(
                Exitoso: false,
                Mensaje: "Error al procesar datos desde caché",
                CodigoError: "ERROR_DESERIALIZACION",
                CodigoHttp: 500
            );
        }

        object? datosFiltrados = datos;
        JsonElement? elementoParaFiltroActivos = null;
        if (elementoJson.ValueKind == JsonValueKind.Array)
        {
            if (classificationId.HasValue)
            {
                datosFiltrados = AplicarFiltroClassificationId(elementoJson, classificationId.Value);
                elementoParaFiltroActivos = datosFiltrados != null
                    ? JsonSerializer.Deserialize<JsonElement>(JsonSerializer.Serialize(datosFiltrados))
                    : (JsonElement?)null;
            }
            else
            {
                elementoParaFiltroActivos = elementoJson;
            }

            if (config.FiltrarSoloActivosEnRespuesta && soloActivos && elementoParaFiltroActivos.HasValue &&
                elementoParaFiltroActivos.Value.ValueKind == JsonValueKind.Array)
            {
                datosFiltrados = AplicarFiltroSoloActivos(elementoParaFiltroActivos.Value);
            }
        }

        if (datosFiltrados == null || DatosEstanVacios(datosFiltrados))
        {
            return null; // Será manejado por el llamador
        }

        // Validar que datosFiltrados no es null antes de crear el resultado
        var datosFinales = datosFiltrados ?? datos;
        
        return new ObtenerCatalogoDinamicoResultado(
            Exitoso: true,
            Datos: datosFinales,
            Mensaje: $"{tipoCatalogo} obtenidos exitosamente"
        );
    }

    /// <summary>
    /// Filtra el array para conservar solo ítems considerados activos.
    /// Activo: propiedad "status" = "ACTIVO" (case-insensitive) o propiedad "activo" = true.
    /// </summary>
    private static object AplicarFiltroSoloActivos(JsonElement elementoJson)
    {
        var elementosFiltrados = elementoJson.EnumerateArray()
            .Where(EsItemActivo)
            .ToList();
        var jsonFiltrado = JsonSerializer.Serialize(elementosFiltrados);
        return JsonSerializer.Deserialize<object>(jsonFiltrado)!;
    }

    private static bool EsItemActivo(JsonElement elemento)
    {
        if (elemento.TryGetProperty("status", out var status))
        {
            var statusStr = status.GetString();
            return !string.IsNullOrEmpty(statusStr) &&
                   statusStr.Equals(Constantes.Affinity.StatusActivo, StringComparison.OrdinalIgnoreCase);
        }
        if (elemento.TryGetProperty("activo", out var activo))
        {
            return activo.ValueKind == JsonValueKind.True;
        }
        if (elemento.TryGetProperty("active", out var active))
        {
            return active.ValueKind == JsonValueKind.True;
        }
        return false;
    }

    private static bool DatosEstanVacios(object datos)
    {
        var datosJson = JsonSerializer.Serialize(datos);
        var datosJsonTrimmed = datosJson.Trim();
        return datosJsonTrimmed == "[]" || datosJsonTrimmed == "null" || 
               (datos is System.Collections.ICollection coleccion && coleccion.Count == 0);
    }

    private static ObtenerCatalogoDinamicoResultado CrearResultadoSinResultados(long? classificationId)
    {
        var mensaje = classificationId.HasValue
            ? $"No se encontraron resultados con classification_id={classificationId.Value}"
            : "No se encontraron resultados";
        
        return new ObtenerCatalogoDinamicoResultado(
            Exitoso: false,
            Mensaje: mensaje,
            CodigoError: "SIN_RESULTADOS",
            CodigoHttp: 404
        );
    }

    private static ObtenerCatalogoDinamicoResultado CrearResultadoErrorInterno(string mensajeError)
    {
        return new ObtenerCatalogoDinamicoResultado(
            Exitoso: false,
            Mensaje: "Error interno al obtener catálogo",
            CodigoError: "ERROR_INTERNO",
            CodigoHttp: 500,
            Errores: new List<string> { mensajeError }
        );
    }

    private async Task<(ObtenerCatalogoDinamicoResultado? error, string? jsonRaw)> ObtenerDesdeAffinityYGuardarEnCacheAsync(
        string tipoCatalogo,
        Dictionary<string, string> parametrosTransformados,
        string claveRedis,
        CancellationToken cancellationToken)
    {
        try
        {
            var jsonRaw = await ObtenerDesdeAffinityAsync(tipoCatalogo, parametrosTransformados, cancellationToken);
            await GuardarEnCacheAsync(claveRedis, jsonRaw, parametrosTransformados, cancellationToken);
            return (null, jsonRaw);
        }
        catch (Exception ex)
        {
            return ManejarErrorAffinity(tipoCatalogo, ex);
        }
    }

    private async Task<string> ObtenerDesdeAffinityAsync(
        string tipoCatalogo,
        Dictionary<string, string> parametrosTransformados,
        CancellationToken cancellationToken)
    {
        return await _affinityCliente.ObtenerCatalogoAsync(
            tipoCatalogo,
            parametrosTransformados.Count > 0 ? parametrosTransformados : null,
            cancellationToken);
    }

    private async Task GuardarEnCacheAsync(
        string claveRedis,
        string jsonRaw,
        Dictionary<string, string> parametrosTransformados,
        CancellationToken cancellationToken)
    {
        var ttl = parametrosTransformados.Count > 0
            ? TimeSpan.FromMinutes(30)
            : TimeSpan.FromHours(24);
        await _cache.GuardarAsync(claveRedis, jsonRaw, ttl, cancellationToken);
    }

    private (ObtenerCatalogoDinamicoResultado error, string? jsonRaw) ManejarErrorAffinity(string tipoCatalogo, Exception ex)
    {
        _loggerEventGrid.Error(
            "Error al obtener catálogo desde Affinity",
            ex,
            new Dictionary<string, string> { { "TipoCatalogo", tipoCatalogo } });
        var resultadoError = new ObtenerCatalogoDinamicoResultado(
            Exitoso: false,
            Mensaje: $"Error al obtener catálogo '{tipoCatalogo}' desde Affinity",
            CodigoError: "ERROR_AFFINITY",
            CodigoHttp: 500,
            Errores: new List<string> { ex.Message }
        );
        return (resultadoError, null);
    }

    private object AplicarFiltroClassificationId(JsonElement elementoJson, long classificationIdBuscado)
    {
        try
        {
            var elementosFiltrados = elementoJson.EnumerateArray()
                .Where(elemento => TieneClassificationIdCoincidente(elemento, classificationIdBuscado))
                .ToList();
            
            // Si no hay resultados después del filtro, retornar array vacío
            if (elementosFiltrados.Count == 0)
            {
                _loggerEventGrid.Info(
                    "No se encontraron elementos con classification_id",
                    new Dictionary<string, string> { { "ClassificationId", classificationIdBuscado.ToString() } });
                return new List<object>();
            }
            
            // Retornar elementos filtrados
            var jsonFiltrado = JsonSerializer.Serialize(elementosFiltrados);
            return JsonSerializer.Deserialize<object>(jsonFiltrado)!;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al aplicar filtro por classification_id, retornando datos sin filtrar",
                ex,
                new Dictionary<string, string> { { "ClassificationId", classificationIdBuscado.ToString() } });
            // Continuar con datos sin filtrar si falla el filtrado
            return JsonSerializer.Deserialize<object>(JsonSerializer.Serialize(elementoJson))!;
        }
    }

    private static bool TieneClassificationIdCoincidente(JsonElement elemento, long classificationIdBuscado)
    {
        // Buscar classification_id en diferentes formatos (snake_case y camelCase)
        if (elemento.TryGetProperty("classification_id", out var classificationIdProp) ||
            elemento.TryGetProperty("classificationId", out classificationIdProp))
        {
            long? classId = ObtenerClassificationIdComoLong(classificationIdProp);
            return classId.HasValue && classId.Value == classificationIdBuscado;
        }
        
        return false;
    }

    private static long? ObtenerClassificationIdComoLong(JsonElement classificationIdProp)
    {
        // Intentar obtener como long primero
        if (classificationIdProp.TryGetInt64(out var classIdLong))
            return classIdLong;
        
        // Si no es long, intentar como int
        if (classificationIdProp.TryGetInt32(out var classIdInt))
            return classIdInt;
        
        return null;
    }

    private (object datos, JsonElement elementoJson) ParsearJsonConHierarchyCode(
        string? jsonRaw,
        CatalogoConfig config,
        string tipoCatalogo)
    {
        if (string.IsNullOrEmpty(jsonRaw))
            throw new InvalidOperationException("jsonRaw no puede ser null o vacío");

        var elementoJson = JsonSerializer.Deserialize<JsonElement>(jsonRaw!);

        // Agregar hierarchy_code recursivamente si está configurado (100% dinámico)
        if (config.AgregarHierarchyCode)
        {
            try
            {
                // Usar método genérico del proyecto común
                var elementoConHierarchyCode = FormatoTexto.AgregarCampoDerivadoCamelCase(
                    elementoJson, 
                    "hierarchy_label", 
                    "hierarchy_code");
                
                var jsonFinal = JsonSerializer.Serialize(elementoConHierarchyCode);
                var datos = JsonSerializer.Deserialize<object>(jsonFinal)!;
                return (datos, elementoConHierarchyCode);
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Warning(
                    "Error al agregar hierarchy_code, retornando datos originales",
                    new Dictionary<string, string>
                    {
                        { "TipoCatalogo", tipoCatalogo },
                        { "ExceptionMessage", ex.Message },
                        { "ExceptionType", ex.GetType().Name }
                    });
                // Continuar con datos originales si falla
            }
        }

        // Parsear sin hierarchy_code
        var datosSinHierarchy = JsonSerializer.Deserialize<object>(jsonRaw!);
        return (datosSinHierarchy!, elementoJson);
    }

}