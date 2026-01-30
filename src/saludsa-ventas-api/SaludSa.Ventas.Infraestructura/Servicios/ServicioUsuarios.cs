using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioUsuarios
/// Usa gRPC cuando está disponible, HTTP como fallback para comunicarse con el microservicio de Usuarios
/// </summary>
public class ServicioUsuarios : IServicioUsuarios
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogIdCompania = "IdCompania";
    private const string ClaveLogIdZona = "IdZona";
    private const string ClaveLogIdLugar = "IdLugar";
    private const string ClaveLogStatusCode = "StatusCode";
    private const string ClaveLogAuthorization = "Authorization";
    private const string ClaveLogIdUsuario = "IdUsuario";
    private const string ClaveLogContentPreview = "ContentPreview";
    private const string TipoEntidadZonasPlural = "Zonas";
    private const string TipoEntidadLugaresPlural = "Lugares";
    
    private readonly HttpClient? _httpClient;
    private readonly IUsuariosGrpcClient? _usuariosGrpcClient;
    private readonly IConfiguration _configuration;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public ServicioUsuarios(
        IConfiguration configuration,
        ILoggerPort loggerEventGrid,
        IHttpContextAccessor? httpContextAccessor = null,
        HttpClient? httpClient = null,
        IUsuariosGrpcClient? usuariosGrpcClient = null)
    {
        _configuration = configuration;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _httpContextAccessor = httpContextAccessor;
        _httpClient = httpClient;
        _usuariosGrpcClient = usuariosGrpcClient;
    }

    public async Task<string?> ObtenerNombreZonaAsync(
        Guid idZona,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        // Intentar usar gRPC primero si está disponible
        if (_usuariosGrpcClient != null)
        {
            try
            {
                var zona = await _usuariosGrpcClient.ObtenerZonaPorIdAsync(idZona, cancellationToken);
                return zona.NombreZona;
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Warning("Error al obtener zona por gRPC, intentando HTTP", new Dictionary<string, string>
                {
                    { ClaveLogIdZona, idZona.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            }
        }

        // Fallback a HTTP
        var nombres = await ObtenerNombresZonasAsync(new[] { idZona }, idCompania, cancellationToken);
        return nombres.GetValueOrDefault(idZona);
    }

    public async Task<string?> ObtenerNombreLugarAsync(
        Guid idLugar,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        // Intentar usar gRPC primero si está disponible
        if (_usuariosGrpcClient != null)
        {
            try
            {
                var lugar = await _usuariosGrpcClient.ObtenerLugarPorIdAsync(idLugar, cancellationToken);
                return lugar.NombreLugar;
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Warning("Error al obtener lugar por gRPC, intentando HTTP", new Dictionary<string, string>
                {
                    { ClaveLogIdLugar, idLugar.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            }
        }

        // Fallback a HTTP
        var nombres = await ObtenerNombresLugaresAsync(new[] { idLugar }, idCompania, cancellationToken);
        return nombres.GetValueOrDefault(idLugar);
    }

    public async Task<Dictionary<Guid, string>> ObtenerNombresZonasAsync(
        IEnumerable<Guid> idsZonas,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info("=== OBTENER NOMBRES ZONAS - INICIO ===", new Dictionary<string, string>
        {
            { "TotalIdsZonas", idsZonas.Count().ToString() },
            { ClaveLogIdCompania, idCompania?.ToString() ?? "null" }
        });
        
        var idsZonasList = idsZonas.Where(id => id != Guid.Empty).Distinct().ToList();
        
        if (idsZonasList.Count == 0)
        {
            _loggerEventGrid.Info("No hay zonas para consultar", new Dictionary<string, string>());
            return new Dictionary<Guid, string>();
        }

        var nombresPorGrpc = await IntentarObtenerZonasPorGrpcAsync(idsZonasList, cancellationToken);
        if (nombresPorGrpc != null)
            return nombresPorGrpc;

        return await ObtenerZonasPorHttpAsync(idsZonasList, idCompania, cancellationToken);
    }

    private async Task<Dictionary<Guid, string>?> IntentarObtenerZonasPorGrpcAsync(
        List<Guid> idsZonasList,
        CancellationToken cancellationToken)
    {
        return await IntentarObtenerPorGrpcAsync(
            idsZonasList,
            TipoEntidadZonasPlural,
            ObtenerNombresZonasPorGrpcAsync,
            cancellationToken);
    }

#pragma warning disable S2325 // Método no puede ser estático porque usa campos de instancia indirectamente (_loggerEventGrid a través de ObtenerPorHttpAsync)
    private async Task<Dictionary<Guid, string>> ObtenerZonasPorHttpAsync(
        List<Guid> idsZonasList,
        Guid? idCompania,
        CancellationToken cancellationToken)
#pragma warning restore S2325
    {
        return await ObtenerPorHttpAsync(
            idsZonasList,
            idCompania,
            TipoEntidadZonasPlural,
            async (idComp, ct) =>
            {
                var jerarquia = await ObtenerJerarquiaZonasAsync(idComp, ct);
                return (jerarquia, jerarquia?.Zonas);
            },
            LogJerarquiaZonasVacia,
            BuscarNombresZonasEnJerarquia,
            cancellationToken);
    }

#pragma warning disable S2325 // Método no puede ser estático porque usa campos de instancia indirectamente (_loggerEventGrid a través de LogJerarquiaVacia)
    private void LogJerarquiaZonasVacia(Guid? idCompania, JerarquiaZonasRespuesta? jerarquiaZonas)
    {
#pragma warning restore S2325
        LogJerarquiaVacia(idCompania, jerarquiaZonas, TipoEntidadZonasPlural, j => j?.Zonas);
    }

    private Dictionary<Guid, string> BuscarNombresZonasEnJerarquia(List<Guid> idsZonasList, List<JerarquiaZonaDto> zonas)
    {
        return BuscarNombresEnJerarquia(
            idsZonasList,
            zonas,
            TipoEntidadZonasPlural,
            ClaveLogIdZona,
            ObtenerTodosIdsZonas,
            BuscarNombreZonaEnJerarquia);
    }


    public async Task<Dictionary<Guid, string>> ObtenerNombresLugaresAsync(
        IEnumerable<Guid> idsLugares,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info("=== OBTENER NOMBRES LUGARES - INICIO ===", new Dictionary<string, string>
        {
            { "TotalIdsLugares", idsLugares.Count().ToString() },
            { ClaveLogIdCompania, idCompania?.ToString() ?? "null" }
        });
        
        var idsLugaresList = idsLugares.Where(id => id != Guid.Empty).Distinct().ToList();
        
        if (idsLugaresList.Count == 0)
        {
            _loggerEventGrid.Info("No hay lugares para consultar", new Dictionary<string, string>());
            return new Dictionary<Guid, string>();
        }

        var nombresPorGrpc = await IntentarObtenerLugaresPorGrpcAsync(idsLugaresList, cancellationToken);
        if (nombresPorGrpc != null)
            return nombresPorGrpc;

        return await ObtenerLugaresPorHttpAsync(idsLugaresList, idCompania, cancellationToken);
    }

    private async Task<Dictionary<Guid, string>?> IntentarObtenerLugaresPorGrpcAsync(
        List<Guid> idsLugaresList,
        CancellationToken cancellationToken)
    {
        return await IntentarObtenerPorGrpcAsync(
            idsLugaresList,
            TipoEntidadLugaresPlural,
            ObtenerNombresLugaresPorGrpcAsync,
            cancellationToken);
    }

    /// <summary>
    /// Método genérico para intentar obtener entidades por gRPC
    /// </summary>
    private async Task<Dictionary<Guid, string>?> IntentarObtenerPorGrpcAsync(
        List<Guid> idsList,
        string tipoEntidadPlural,
        Func<IEnumerable<Guid>, CancellationToken, Task<Dictionary<Guid, string>>> obtenerPorGrpc,
        CancellationToken cancellationToken)
    {
        if (idsList.Count > 10 || _usuariosGrpcClient == null)
        {
            if (_usuariosGrpcClient == null)
            {
                _loggerEventGrid.Info("Cliente gRPC no disponible, usando HTTP directamente", new Dictionary<string, string>());
            }
            return null;
        }

        try
        {
            _loggerEventGrid.Info($"Intentando obtener {tipoEntidadPlural} por gRPC", new Dictionary<string, string>
            {
                { $"Total{tipoEntidadPlural}", idsList.Count.ToString() }
            });
            
            var nombresPorGrpc = await obtenerPorGrpc(idsList, cancellationToken);
            if (nombresPorGrpc.Count == idsList.Count)
            {
                _loggerEventGrid.Info($"{tipoEntidadPlural} obtenidos exitosamente por gRPC", new Dictionary<string, string>
                {
                    { $"Total{tipoEntidadPlural}Obtenidos", nombresPorGrpc.Count.ToString() }
                });
                return nombresPorGrpc;
            }
            
            _loggerEventGrid.Warning($"gRPC no devolvió todos los {tipoEntidadPlural} solicitados, usando HTTP como fallback", new Dictionary<string, string>
            {
                { $"{tipoEntidadPlural}Solicitados", idsList.Count.ToString() },
                { $"{tipoEntidadPlural}Obtenidos", nombresPorGrpc.Count.ToString() }
            });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning($"Error al obtener {tipoEntidadPlural} por gRPC, usando HTTP como fallback", new Dictionary<string, string>
            {
                { ClaveLogMensaje, ex.Message },
                { "TipoExcepcion", ex.GetType().Name },
                { "StackTrace", ex.StackTrace ?? "null" }
            });
        }

        return null;
    }

    private async Task<Dictionary<Guid, string>> ObtenerLugaresPorHttpAsync(
        List<Guid> idsLugaresList,
        Guid? idCompania,
        CancellationToken cancellationToken)
    {
        return await ObtenerPorHttpAsync(
            idsLugaresList,
            idCompania,
            TipoEntidadLugaresPlural,
            async (idComp, ct) =>
            {
                var jerarquia = await ObtenerJerarquiaLugaresAsync(idComp, ct);
                return (jerarquia, jerarquia?.Lugares);
            },
            LogJerarquiaLugaresVacia,
            BuscarNombresLugaresEnJerarquia,
            cancellationToken);
    }

    /// <summary>
    /// Método genérico para obtener entidades por HTTP
    /// </summary>
    private async Task<Dictionary<Guid, string>> ObtenerPorHttpAsync<TJerarquia, TItem>(
        List<Guid> idsList,
        Guid? idCompania,
        string tipoEntidadPlural,
        Func<Guid?, CancellationToken, Task<(TJerarquia? jerarquia, List<TItem>? items)>> obtenerJerarquiaYItems,
        Action<Guid?, TJerarquia?> logJerarquiaVacia,
        Func<List<Guid>, List<TItem>, Dictionary<Guid, string>> buscarNombres,
        CancellationToken cancellationToken) where TJerarquia : class
    {
        try
        {
            _loggerEventGrid.Info($"Obteniendo jerarquía de {tipoEntidadPlural} por HTTP", new Dictionary<string, string>
            {
                { ClaveLogIdCompania, idCompania?.ToString() ?? "null" },
                { $"Total{tipoEntidadPlural}Solicitados", idsList.Count.ToString() }
            });
            
            var (jerarquia, items) = await obtenerJerarquiaYItems(idCompania, cancellationToken);
            
            if (jerarquia == default || items == null || items.Count == 0)
            {
                logJerarquiaVacia(idCompania, jerarquia);
                return new Dictionary<Guid, string>();
            }

            return buscarNombres(idsList, items);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                $"Error al obtener nombres de {tipoEntidadPlural}",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { ClaveLogIdCompania, idCompania?.ToString() ?? "null" }
                });
            return new Dictionary<Guid, string>();
        }
    }

    private void LogJerarquiaLugaresVacia(Guid? idCompania, JerarquiaLugaresRespuesta? jerarquiaLugares)
    {
        LogJerarquiaVacia(idCompania, jerarquiaLugares, TipoEntidadLugaresPlural, j => j?.Lugares);
    }

#pragma warning disable S2325 // Método no puede ser estático porque usa campos de instancia indirectamente (_loggerEventGrid a través de BuscarNombresEnJerarquia)
    private Dictionary<Guid, string> BuscarNombresLugaresEnJerarquia(List<Guid> idsLugaresList, List<JerarquiaLugarDto> lugares)
    {
#pragma warning restore S2325
        return BuscarNombresEnJerarquia(
            idsLugaresList,
            lugares,
            TipoEntidadLugaresPlural,
            ClaveLogIdLugar,
            ObtenerTodosIdsLugares,
            BuscarNombreLugarEnJerarquia);
    }


    // Métodos genéricos helper para reducir duplicación
    private void LogJerarquiaVacia<T>(
        Guid? idCompania,
        T? jerarquia,
        string tipoEntidadPlural,
        Func<T?, System.Collections.ICollection?> obtenerColeccion) where T : class
    {
        _loggerEventGrid.Warning($"No se encontraron {tipoEntidadPlural} en la jerarquía HTTP", new Dictionary<string, string>
        {
            { ClaveLogIdCompania, idCompania?.ToString() ?? "null" },
            { "JerarquiaNull", (jerarquia == default).ToString() },
            { $"{tipoEntidadPlural}Null", (obtenerColeccion(jerarquia) == null).ToString() },
            { $"Total{tipoEntidadPlural}", obtenerColeccion(jerarquia)?.Count.ToString() ?? "0" }
        });
    }

    private Dictionary<Guid, string> BuscarNombresEnJerarquia<T>(
        List<Guid> idsList,
        List<T> items,
        string tipoEntidadPlural,
        string claveLogId,
        Func<List<T>, HashSet<Guid>> obtenerTodosIds,
        Func<List<T>, Guid, string?> buscarNombre)
    {
        var nombresDict = new Dictionary<Guid, string>();
        var idsDisponibles = obtenerTodosIds(items);
        var idsDisponiblesList = idsDisponibles.ToList();
        
        LogIdsDisponibles(idsDisponiblesList, tipoEntidadPlural);
        
        foreach (var id in idsList)
        {
            var nombre = buscarNombre(items, id);
            if (!string.IsNullOrWhiteSpace(nombre))
            {
                nombresDict[id] = nombre;
                LogEntidadEncontrada(id, nombre, tipoEntidadPlural, claveLogId, $"Nombre{tipoEntidadPlural}");
            }
            else
            {
                LogEntidadNoEncontrada(id, idsDisponiblesList, tipoEntidadPlural, claveLogId, $"Id{tipoEntidadPlural}ExisteEnJerarquia");
            }
        }

        LogResumenObtenidas(idsList, nombresDict, tipoEntidadPlural);
        return nombresDict;
    }

    private void LogIdsDisponibles(List<Guid> idsDisponibles, string tipoEntidadPlural)
    {
        _loggerEventGrid.Info($"IDs de {tipoEntidadPlural} disponibles en la jerarquía", new Dictionary<string, string>
        {
            { $"Total{tipoEntidadPlural}Disponibles", idsDisponibles.Count.ToString() },
            { $"Ids{tipoEntidadPlural}Disponibles", string.Join(", ", idsDisponibles.Take(10).Select(id => id.ToString())) }
        });
    }

    private void LogEntidadEncontrada(Guid id, string nombre, string tipoEntidad, string claveLogId, string claveNombre)
    {
        _loggerEventGrid.Info($"{tipoEntidad} encontrado en jerarquía", new Dictionary<string, string>
        {
            { claveLogId, id.ToString() },
            { claveNombre, nombre }
        });
    }

    private void LogEntidadNoEncontrada(Guid id, List<Guid> idsDisponibles, string tipoEntidad, string claveLogId, string claveExiste)
    {
        _loggerEventGrid.Warning($"{tipoEntidad} no encontrado en jerarquía", new Dictionary<string, string>
        {
            { claveLogId, id.ToString() },
            { claveExiste, idsDisponibles.Contains(id).ToString() }
        });
    }

    private void LogResumenObtenidas(List<Guid> idsList, Dictionary<Guid, string> nombresDict, string tipoEntidadPlural)
    {
        _loggerEventGrid.Info($"{tipoEntidadPlural} obtenidos por HTTP", new Dictionary<string, string>
        {
            { $"Total{tipoEntidadPlural}Solicitados", idsList.Count.ToString() },
            { $"Total{tipoEntidadPlural}Encontrados", nombresDict.Count.ToString() },
            { $"{tipoEntidadPlural}NoEncontrados", (idsList.Count - nombresDict.Count).ToString() },
            { $"Ids{tipoEntidadPlural}Solicitados", string.Join(", ", idsList.Select(id => id.ToString())) }
        });
    }

    /// <summary>
    /// Obtiene la jerarquía completa de zonas desde la API de usuarios
    /// </summary>
    private async Task<JerarquiaZonasRespuesta?> ObtenerJerarquiaZonasAsync(
        Guid? idCompania,
        CancellationToken cancellationToken)
    {
        return await ObtenerJerarquiaAsync<JerarquiaZonasRespuesta>(
            idCompania,
            TipoEntidadZonasPlural,
            cancellationToken);
    }

    /// <summary>
    /// Obtiene la jerarquía completa de lugares desde la API de usuarios
    /// </summary>
    private async Task<JerarquiaLugaresRespuesta?> ObtenerJerarquiaLugaresAsync(
        Guid? idCompania,
        CancellationToken cancellationToken)
    {
        return await ObtenerJerarquiaAsync<JerarquiaLugaresRespuesta>(
            idCompania,
            TipoEntidadLugaresPlural,
            cancellationToken);
    }

    /// <summary>
    /// Método genérico para obtener jerarquías (zonas o lugares) desde la API de usuarios
    /// </summary>
    private async Task<T?> ObtenerJerarquiaAsync<T>(
        Guid? idCompania,
        string tipoEntidadPlural,
        CancellationToken cancellationToken) where T : class
    {
        if (_httpClient == null)
        {
            _loggerEventGrid.Warning($"HttpClient no está configurado para obtener jerarquía de {tipoEntidadPlural}", new Dictionary<string, string>());
            return null;
        }

        var usuariosApiUrl = _configuration["Usuarios:BaseUrl"];
        
        if (string.IsNullOrEmpty(usuariosApiUrl))
        {
            _loggerEventGrid.Warning("No se configuró la URL del microservicio de Usuarios", new Dictionary<string, string>());
            return null;
        }

        var url = idCompania.HasValue
            ? $"{usuariosApiUrl.TrimEnd('/')}/api/{tipoEntidadPlural}/v1/compania/{idCompania.Value}"
            : $"{usuariosApiUrl.TrimEnd('/')}/api/{tipoEntidadPlural}/v1/compania";

        _loggerEventGrid.Info($"Llamando a API HTTP para obtener jerarquía de {tipoEntidadPlural}", new Dictionary<string, string>
        {
            { "Url", url },
            { ClaveLogIdCompania, idCompania?.ToString() ?? "null" },
            { "HttpClientConfigurado", (_httpClient != null).ToString() }
        });

        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            AgregarTokenAutenticacion(request);

            var response = await _httpClient!.SendAsync(request, cancellationToken);
            
            _loggerEventGrid.Info($"Respuesta HTTP recibida para jerarquía de {tipoEntidadPlural}", new Dictionary<string, string>
            {
                { ClaveLogStatusCode, response.StatusCode.ToString() },
                { "IsSuccessStatusCode", response.IsSuccessStatusCode.ToString() },
                { "Url", url }
            });
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _loggerEventGrid.Warning($"Error al obtener jerarquía de {tipoEntidadPlural}", new Dictionary<string, string>
                {
                    { ClaveLogStatusCode, response.StatusCode.ToString() },
                    { "Url", url },
                    { "ErrorContent", errorContent.Length > 500 ? string.Concat(errorContent.AsSpan(0, 500), "...") : errorContent }
                });
                return null;
            }

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            _loggerEventGrid.Info($"Contenido HTTP recibido para jerarquía de {tipoEntidadPlural}", new Dictionary<string, string>
            {
                { "ContentLength", content.Length.ToString() },
                { ClaveLogContentPreview, content.Length > 200 ? string.Concat(content.AsSpan(0, 200), "...") : content }
            });
            
            var respuestaApi = JsonSerializer.Deserialize<RespuestaApi<T>>(content, JsonOptions);
            
            if (respuestaApi?.Data != null)
            {
                // Obtener el contador usando reflexión basado en el nombre del tipo de entidad
                var countProperty = typeof(T).GetProperty(tipoEntidadPlural);
                var count = countProperty?.GetValue(respuestaApi.Data) as System.Collections.ICollection;
                _loggerEventGrid.Info($"Jerarquía de {tipoEntidadPlural} deserializada exitosamente", new Dictionary<string, string>
                {
                    { $"Total{tipoEntidadPlural}", count?.Count.ToString() ?? "0" }
                });
            }
            else
            {
                _loggerEventGrid.Warning($"No se pudo deserializar la respuesta de jerarquía de {tipoEntidadPlural}", new Dictionary<string, string>
                {
                    { "RespuestaNull", (respuestaApi == null).ToString() },
                    { "DataNull", (respuestaApi?.Data == null).ToString() }
                });
            }
            
            return respuestaApi?.Data;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                $"Error al llamar a la API de usuarios para obtener {tipoEntidadPlural}",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { "Url", url }
                });
            return null;
        }
    }

    /// <summary>
    /// Busca recursivamente el nombre de una zona en la jerarquía
    /// </summary>
    private static string? BuscarNombreZonaEnJerarquia(List<JerarquiaZonaDto> zonas, Guid idZona)
    {
        return BuscarNombreEnJerarquia(
            zonas,
            idZona,
            z => z.IdZona,
            z => z.NombreZona,
            z => z.Hijos);
    }

    /// <summary>
    /// Busca recursivamente el nombre de un lugar en la jerarquía
    /// </summary>
    private static string? BuscarNombreLugarEnJerarquia(List<JerarquiaLugarDto> lugares, Guid idLugar)
    {
        return BuscarNombreEnJerarquia(
            lugares,
            idLugar,
            l => l.IdLugar,
            l => l.NombreLugar,
            l => l.Hijos);
    }

    /// <summary>
    /// Método genérico para buscar recursivamente un nombre en una jerarquía
    /// </summary>
    private static string? BuscarNombreEnJerarquia<T>(
        List<T> items,
        Guid idBuscado,
        Func<T, Guid> obtenerId,
        Func<T, string> obtenerNombre,
        Func<T, List<T>?> obtenerHijos)
    {
        foreach (var item in items)
        {
            if (obtenerId(item) == idBuscado)
            {
                return obtenerNombre(item);
            }

            var hijos = obtenerHijos(item);
            if (hijos != null && hijos.Count > 0)
            {
                var nombreEnHijos = BuscarNombreEnJerarquia(hijos, idBuscado, obtenerId, obtenerNombre, obtenerHijos);
                if (!string.IsNullOrWhiteSpace(nombreEnHijos))
                {
                    return nombreEnHijos;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Obtiene todos los IDs de zonas disponibles en la jerarquía (para debugging)
    /// </summary>
    private static HashSet<Guid> ObtenerTodosIdsZonas(List<JerarquiaZonaDto> zonas)
    {
        return ObtenerTodosIds(zonas, z => z.IdZona, z => z.Hijos);
    }

    /// <summary>
    /// Obtiene todos los IDs de lugares disponibles en la jerarquía (para debugging)
    /// </summary>
    private static HashSet<Guid> ObtenerTodosIdsLugares(List<JerarquiaLugarDto> lugares)
    {
        return ObtenerTodosIds(lugares, l => l.IdLugar, l => l.Hijos);
    }

    /// <summary>
    /// Método genérico para obtener todos los IDs de una jerarquía recursivamente
    /// </summary>
    private static HashSet<Guid> ObtenerTodosIds<T>(
        List<T> items,
        Func<T, Guid> obtenerId,
        Func<T, List<T>?> obtenerHijos)
    {
        var ids = new HashSet<Guid>();
        foreach (var item in items)
        {
            ids.Add(obtenerId(item));
            var hijos = obtenerHijos(item);
            if (hijos != null && hijos.Count > 0)
            {
                var idsHijos = ObtenerTodosIds(hijos, obtenerId, obtenerHijos);
                foreach (var id in idsHijos)
                {
                    ids.Add(id);
                }
            }
        }
        return ids;
    }

    /// <summary>
    /// Agrega el token de autenticación del contexto HTTP actual a la solicitud
    /// </summary>
    private void AgregarTokenAutenticacion(HttpRequestMessage request)
    {
        if (_httpContextAccessor?.HttpContext?.Request?.Headers != null)
        {
            // Intentar obtener el header Authorization de diferentes formas
            string? authorizationHeader = null;
            
            // Primero intentar desde Request.Headers.Authorization (formato parseado)
            if (_httpContextAccessor.HttpContext.Request.Headers.TryGetValue(ClaveLogAuthorization, out var authHeaderValues))
            {
                authorizationHeader = authHeaderValues.FirstOrDefault();
            }
            
            // Si no está disponible, intentar desde el header directo
            if (string.IsNullOrEmpty(authorizationHeader))
            {
                authorizationHeader = _httpContextAccessor.HttpContext.Request.Headers[ClaveLogAuthorization].FirstOrDefault();
            }
            
            if (!string.IsNullOrEmpty(authorizationHeader))
            {
                // Asegurarse de que el header tenga el formato correcto (Bearer <token>)
                if (!authorizationHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    authorizationHeader = $"Bearer {authorizationHeader}";
                }
                
                request.Headers.Add(ClaveLogAuthorization, authorizationHeader);
                _loggerEventGrid.Info("Token de autenticación agregado a la solicitud HTTP", new Dictionary<string, string>
                {
                    { "TokenLength", authorizationHeader.Length.ToString() },
                    { "TokenPreview", authorizationHeader.Length > 30 ? string.Concat(authorizationHeader.AsSpan(0, 30), "...") : authorizationHeader },
                    { "HasBearerPrefix", authorizationHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase).ToString() }
                });
            }
            else
            {
                _loggerEventGrid.Warning("No se encontró token de autenticación en el contexto HTTP", new Dictionary<string, string>
                {
                    { "HttpContextNull", (_httpContextAccessor.HttpContext == null).ToString() },
                    { "HeadersNull", (_httpContextAccessor.HttpContext?.Request?.Headers == null).ToString() },
                    { "AuthorizationHeaderExists", _httpContextAccessor.HttpContext?.Request?.Headers?.ContainsKey("Authorization").ToString() ?? "null" }
                });
            }
        }
        else
        {
            _loggerEventGrid.Warning("HttpContextAccessor no está disponible para agregar token de autenticación", new Dictionary<string, string>());
        }
    }

    /// <summary>
    /// Obtiene nombres de zonas usando gRPC cuando es posible (más eficiente para consultas individuales)
    /// </summary>
    private async Task<Dictionary<Guid, string>> ObtenerNombresZonasPorGrpcAsync(
        IEnumerable<Guid> idsZonas,
        CancellationToken cancellationToken)
    {
        var nombresDict = new Dictionary<Guid, string>();

        if (_usuariosGrpcClient == null)
        {
            return nombresDict;
        }

        foreach (var idZona in idsZonas)
        {
            try
            {
                var zona = await _usuariosGrpcClient.ObtenerZonaPorIdAsync(idZona, cancellationToken);
                nombresDict[idZona] = zona.NombreZona;
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Warning("Error al obtener zona por gRPC", new Dictionary<string, string>
                {
                    { ClaveLogIdZona, idZona.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            }
        }

        return nombresDict;
    }

    /// <summary>
    /// Obtiene nombres de lugares usando gRPC cuando es posible (más eficiente para consultas individuales)
    /// </summary>
    private async Task<Dictionary<Guid, string>> ObtenerNombresLugaresPorGrpcAsync(
        IEnumerable<Guid> idsLugares,
        CancellationToken cancellationToken)
    {
        var nombresDict = new Dictionary<Guid, string>();

        if (_usuariosGrpcClient == null)
        {
            return nombresDict;
        }

        foreach (var idLugar in idsLugares)
        {
            try
            {
                var lugar = await _usuariosGrpcClient.ObtenerLugarPorIdAsync(idLugar, cancellationToken);
                nombresDict[idLugar] = lugar.NombreLugar;
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Warning("Error al obtener lugar por gRPC", new Dictionary<string, string>
                {
                    { ClaveLogIdLugar, idLugar.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            }
        }

        return nombresDict;
    }

    /// <inheritdoc />
    public async Task<(int? IdAffinity, bool Encontrado)> ObtenerIdAffinityPorCompaniaAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        // Intentar usar gRPC primero si está disponible
        if (_usuariosGrpcClient != null)
        {
            try
            {
                return await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(idCompania, cancellationToken);
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error(
                    "Error al obtener IdAffinity por compañía mediante gRPC",
                    ex,
                    new Dictionary<string, string>
                    {
                        { ClaveLogIdCompania, idCompania.ToString() },
                        { ClaveLogMensaje, ex.Message }
                    });
                throw;
            }
        }

        // Si gRPC no está disponible, lanzar excepción ya que no hay fallback HTTP para este método
        throw new InvalidOperationException(
            "El cliente gRPC no está configurado. No se puede obtener IdAffinity por compañía sin gRPC.");
    }

    /// <summary>
    /// Obtiene información de múltiples usuarios/vendedores por sus IDs mediante HTTP
    /// </summary>
    public async Task<Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion)>> ObtenerInformacionUsuariosAsync(
        IEnumerable<Guid> idsUsuarios,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info("=== OBTENER INFORMACION USUARIOS - INICIO ===", new Dictionary<string, string>
        {
            { "TotalIdsUsuarios", idsUsuarios.Count().ToString() },
            { ClaveLogIdCompania, idCompania?.ToString() ?? "null" }
        });
        
        var idsUsuariosList = idsUsuarios.Where(id => id != Guid.Empty).Distinct().ToList();
        
        if (idsUsuariosList.Count == 0)
        {
            _loggerEventGrid.Info("No hay usuarios para consultar", new Dictionary<string, string>());
            return new Dictionary<Guid, (string?, string?)>();
        }

        if (_httpClient == null)
        {
            _loggerEventGrid.Warning("HttpClient no está configurado para obtener información de usuarios", new Dictionary<string, string>());
            return new Dictionary<Guid, (string?, string?)>();
        }

        var usuariosApiUrl = _configuration["Usuarios:BaseUrl"];
        
        if (string.IsNullOrEmpty(usuariosApiUrl))
        {
            _loggerEventGrid.Warning("No se configuró la URL del microservicio de Usuarios", new Dictionary<string, string>());
            return new Dictionary<Guid, (string?, string?)>();
        }

        _loggerEventGrid.Info("Iniciando obtención de información de usuarios por HTTP", new Dictionary<string, string>
        {
            { "TotalUsuarios", idsUsuariosList.Count.ToString() },
            { ClaveLogIdCompania, idCompania?.ToString() ?? "null" },
            { "UsuariosApiUrl", usuariosApiUrl }
        });

        var usuariosDict = new Dictionary<Guid, (string?, string?)>();

        // Consultar cada usuario individualmente (el API de usuarios no tiene endpoint batch)
        // Para optimizar, podríamos hacer las consultas en paralelo
        var tareasUsuarios = idsUsuariosList.Select(async idUsuario =>
            await ObtenerInformacionUsuarioIndividualAsync(idUsuario, usuariosApiUrl, idCompania, cancellationToken));

        var resultados = await Task.WhenAll(tareasUsuarios);
        foreach (var (idUsuario, info) in resultados)
        {
            usuariosDict[idUsuario] = info;
        }

        LogResumenUsuariosObtenidos(idsUsuariosList, usuariosDict);
        return usuariosDict;
    }

    private async Task<(Guid idUsuario, (string? nombreCompleto, string? numeroIdentificacion) info)> ObtenerInformacionUsuarioIndividualAsync(
        Guid idUsuario,
        string usuariosApiUrl,
        Guid? idCompania,
        CancellationToken cancellationToken)
    {
        try
        {
            var url = $"{usuariosApiUrl.TrimEnd('/')}/api/usuarios/v1/{idUsuario}";
            if (idCompania.HasValue)
            {
                url += $"?idCompania={idCompania.Value}";
            }
            
            _loggerEventGrid.Info("Consultando información de usuario individual", new Dictionary<string, string>
            {
                { ClaveLogIdUsuario, idUsuario.ToString() },
                { ClaveLogIdCompania, idCompania?.ToString() ?? "null" },
                { "Url", url }
            });
            
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            AgregarTokenAutenticacion(request);

            var response = await _httpClient!.SendAsync(request, cancellationToken);
            
            _loggerEventGrid.Info("Respuesta recibida para usuario individual", new Dictionary<string, string>
            {
                { ClaveLogIdUsuario, idUsuario.ToString() },
                { ClaveLogStatusCode, response.StatusCode.ToString() },
                { "IsSuccessStatusCode", response.IsSuccessStatusCode.ToString() }
            });
            
            if (response.IsSuccessStatusCode)
            {
                return await ProcesarRespuestaExitosaUsuarioAsync(idUsuario, response, cancellationToken);
            }
            
            await ProcesarRespuestaErrorUsuarioAsync(idUsuario, response, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener información de usuario",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdUsuario, idUsuario.ToString() },
                    { ClaveLogIdCompania, idCompania?.ToString() ?? "null" },
                    { ClaveLogMensaje, ex.Message }
                });
        }
        
        return (idUsuario, ((string?)null, (string?)null));
    }

    private async Task<(Guid idUsuario, (string? nombreCompleto, string? numeroIdentificacion) info)> ProcesarRespuestaExitosaUsuarioAsync(
        Guid idUsuario,
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        
        LogRespuestaApiUsuarioRecibida(idUsuario, content);
        
        try
        {
            // Primero verificar si la respuesta tiene status: false (error del servicio externo)
            var respuestaConStatus = JsonSerializer.Deserialize<RespuestaApiConStatus>(content, JsonOptions);
            
            if (respuestaConStatus != null && respuestaConStatus.Status == false)
            {
                // El servicio externo retornó HTTP 200 pero con status: false
                var mensajeError = ExtraerMensajeErrorDesdeRespuesta(respuestaConStatus, content);
                
                _loggerEventGrid.Error(
                    "El servicio externo retornó error en la respuesta (status: false)",
                    null,
                    new Dictionary<string, string>
                    {
                        { ClaveLogIdUsuario, idUsuario.ToString() },
                        { ClaveLogMensaje, mensajeError },
                        { ClaveLogContentPreview, content.Length > 1000 ? string.Concat(content.AsSpan(0, 1000), "...") : content }
                    });
                
                // Lanzar excepción para que se propague el error correctamente
                throw new InvalidOperationException(mensajeError);
            }
            
            var respuestaApi = JsonSerializer.Deserialize<RespuestaApi<UsuarioDto>>(content, JsonOptions);
            
            if (respuestaApi?.Data != null)
            {
                _loggerEventGrid.Info("Datos de usuario deserializados correctamente", new Dictionary<string, string>
                {
                    { ClaveLogIdUsuario, idUsuario.ToString() },
                    { "NombreCompleto", respuestaApi.Data.NombreCompleto ?? "null" },
                    { "Nombre", respuestaApi.Data.Nombre ?? "null" },
                    { "Apellido", respuestaApi.Data.Apellido ?? "null" },
                    { "Identificacion", respuestaApi.Data.Identificacion ?? "null" }
                });
                
                return ProcesarDatosUsuario(idUsuario, respuestaApi.Data);
            }
            
            LogRespuestaSinDatos(idUsuario, respuestaApi);
        }
        catch (InvalidOperationException)
        {
            // Re-lanzar excepciones de negocio
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al deserializar respuesta de usuario",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdUsuario, idUsuario.ToString() },
                    { ClaveLogContentPreview, content.Length > 500 ? string.Concat(content.AsSpan(0, 500), "...") : content }
                });
        }
        
        return (idUsuario, ((string?)null, (string?)null));
    }
    
    private static string ExtraerMensajeErrorDesdeRespuesta(RespuestaApiConStatus respuesta, string contenidoCompleto)
    {
        // Intentar extraer el mensaje del objeto error
        if (respuesta.Error.HasValue && respuesta.Error.Value.ValueKind == JsonValueKind.Object)
        {
            var errorElement = respuesta.Error.Value;
            
            if (errorElement.TryGetProperty("message", out var messageElement))
            {
                var mensaje = messageElement.GetString();
                if (!string.IsNullOrWhiteSpace(mensaje))
                {
                    // Si el mensaje contiene JSON de error de Affinity, extraerlo
                    if (SaludSa.Compartido.Utilities.AffinityErrorHelper.EsJsonErrorAffinity(mensaje))
                    {
                        return mensaje;
                    }
                    return mensaje;
                }
            }
            
            // Intentar extraer desde errors.error array
            if (errorElement.TryGetProperty("errors", out var errorsElement) && errorsElement.ValueKind == JsonValueKind.Object)
            {
                if (errorsElement.TryGetProperty("error", out var errorArray) && errorArray.ValueKind == JsonValueKind.Array && errorArray.GetArrayLength() > 0)
                {
                    var primerError = errorArray[0].GetString();
                    if (!string.IsNullOrWhiteSpace(primerError))
                    {
                        return primerError;
                    }
                }
            }
        }
        
        // Si hay un mensaje en el nivel superior
        if (!string.IsNullOrWhiteSpace(respuesta.Message))
        {
            return respuesta.Message;
        }
        
        // Si no se puede extraer, devolver el contenido completo o un mensaje genérico
        return contenidoCompleto.Length > 500 ? string.Concat(contenidoCompleto.AsSpan(0, 500), "...") : contenidoCompleto;
    }
    
    // DTO para deserializar respuestas del servicio externo que incluyen status booleano
    private sealed class RespuestaApiConStatus
    {
        [System.Text.Json.Serialization.JsonPropertyName("status")]
        public bool Status { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("data")]
        public System.Text.Json.JsonElement? Data { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("error")]
        public System.Text.Json.JsonElement? Error { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("message")]
        public string? Message { get; set; }
    }

    private void LogRespuestaApiUsuarioRecibida(Guid idUsuario, string content)
    {
        _loggerEventGrid.Info("Respuesta del API de usuarios recibida", new Dictionary<string, string>
        {
            { ClaveLogIdUsuario, idUsuario.ToString() },
            { "ContentLength", content.Length.ToString() },
            { ClaveLogContentPreview, content.Length > 200 ? string.Concat(content.AsSpan(0, 200), "...") : content }
        });
    }

    private (Guid idUsuario, (string? nombreCompleto, string? numeroIdentificacion) info) ProcesarDatosUsuario(
        Guid idUsuario,
        UsuarioDto usuario)
    {
        var nombreCompleto = !string.IsNullOrWhiteSpace(usuario.NombreCompleto)
            ? usuario.NombreCompleto
            : $"{usuario.Nombre} {usuario.Apellido}".Trim();
        
        LogUsuarioObtenidoExitosamente(idUsuario, nombreCompleto, usuario.Identificacion);
        
        return (idUsuario, (nombreCompleto, usuario.Identificacion));
    }

    private void LogUsuarioObtenidoExitosamente(Guid idUsuario, string? nombreCompleto, string? identificacion)
    {
        _loggerEventGrid.Info("Usuario obtenido exitosamente", new Dictionary<string, string>
        {
            { ClaveLogIdUsuario, idUsuario.ToString() },
            { "NombreCompleto", nombreCompleto ?? "null" },
            { "Identificacion", identificacion ?? "null" }
        });
    }

    private void LogRespuestaSinDatos(Guid idUsuario, RespuestaApi<UsuarioDto>? respuestaApi)
    {
        _loggerEventGrid.Warning("Respuesta del API no contiene datos", new Dictionary<string, string>
        {
            { ClaveLogIdUsuario, idUsuario.ToString() },
            { "RespuestaNull", (respuestaApi == null).ToString() },
            { "DataNull", (respuestaApi?.Data == null).ToString() }
        });
    }

    private async Task ProcesarRespuestaErrorUsuarioAsync(
        Guid idUsuario,
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
        _loggerEventGrid.Warning("Error al obtener usuario", new Dictionary<string, string>
        {
            { ClaveLogIdUsuario, idUsuario.ToString() },
            { ClaveLogStatusCode, response.StatusCode.ToString() },
            { "ErrorContent", errorContent.Length > 500 ? string.Concat(errorContent.AsSpan(0, 500), "...") : errorContent }
        });
    }

    private void LogResumenUsuariosObtenidos(
        List<Guid> idsUsuariosList,
        Dictionary<Guid, (string?, string?)> usuariosDict)
    {
        _loggerEventGrid.Info("Información de usuarios obtenida por HTTP", new Dictionary<string, string>
        {
            { "TotalUsuariosSolicitados", idsUsuariosList.Count.ToString() },
            { "TotalUsuariosObtenidos", usuariosDict.Count.ToString() },
            { "UsuariosConNombre", usuariosDict.Count(kvp => !string.IsNullOrWhiteSpace(kvp.Value.Item1)).ToString() },
            { "UsuariosConIdentificacion", usuariosDict.Count(kvp => !string.IsNullOrWhiteSpace(kvp.Value.Item2)).ToString() }
        });
    }

    // DTO para deserializar las respuestas de la API de usuarios
    // Nota: Usamos RespuestaApi<T> de SaludSa.Compartido que tiene Data (mayúscula) y Resultado
    private sealed record UsuarioDto(
        Guid IdUsuario,
        string Correo,
        string Nombre,
        string Apellido,
        string? NombreCompleto,
        string Identificacion);
    
    private sealed record JerarquiaZonasRespuesta(
        Guid IdCompania,
        List<JerarquiaZonaDto> Zonas);
    
    private sealed record JerarquiaZonaDto(
        Guid IdZona,
        Guid IdCompania,
        Guid? IdZonaPadre,
        string TipoZona,
        string NombreZona,
        string RutaZona,
        int Nivel,
        bool Activo,
        List<JerarquiaZonaDto>? Hijos);
    
    private sealed record JerarquiaLugaresRespuesta(
        Guid IdCompania,
        int? IdAffinity,
        List<JerarquiaLugarDto> Lugares);
    
    private sealed record JerarquiaLugarDto(
        Guid IdLugar,
        Guid IdCompania,
        Guid IdZona,
        Guid? IdLugarPadre,
        string CodigoLugar,
        string NombreLugar,
        bool Activo,
        List<JerarquiaLugarDto>? Hijos);
}
