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
        if (idsZonasList.Count > 10 || _usuariosGrpcClient == null)
        {
            if (_usuariosGrpcClient == null)
            {
                _loggerEventGrid.Info("Cliente gRPC no disponible, usando HTTP directamente", new Dictionary<string, string>());
            }
            return null;
        }

        try
        {
            _loggerEventGrid.Info("Intentando obtener zonas por gRPC", new Dictionary<string, string>
            {
                { "TotalZonas", idsZonasList.Count.ToString() }
            });
            
            var nombresPorGrpc = await ObtenerNombresZonasPorGrpcAsync(idsZonasList, cancellationToken);
            if (nombresPorGrpc.Count == idsZonasList.Count)
            {
                _loggerEventGrid.Info("Zonas obtenidas exitosamente por gRPC", new Dictionary<string, string>
                {
                    { "TotalZonasObtenidas", nombresPorGrpc.Count.ToString() }
                });
                return nombresPorGrpc;
            }
            
            _loggerEventGrid.Warning("gRPC no devolvió todas las zonas solicitadas, usando HTTP como fallback", new Dictionary<string, string>
            {
                { "ZonasSolicitadas", idsZonasList.Count.ToString() },
                { "ZonasObtenidas", nombresPorGrpc.Count.ToString() }
            });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning("Error al obtener zonas por gRPC, usando HTTP como fallback", new Dictionary<string, string>
            {
                { ClaveLogMensaje, ex.Message },
                { "TipoExcepcion", ex.GetType().Name },
                { "StackTrace", ex.StackTrace ?? "null" }
            });
        }

        return null;
    }

    private async Task<Dictionary<Guid, string>> ObtenerZonasPorHttpAsync(
        List<Guid> idsZonasList,
        Guid? idCompania,
        CancellationToken cancellationToken)
    {
        try
        {
            _loggerEventGrid.Info("Obteniendo jerarquía de zonas por HTTP", new Dictionary<string, string>
            {
                { ClaveLogIdCompania, idCompania?.ToString() ?? "null" },
                { "TotalZonasSolicitadas", idsZonasList.Count.ToString() }
            });
            
            var jerarquiaZonas = await ObtenerJerarquiaZonasAsync(idCompania, cancellationToken);
            
            if (jerarquiaZonas == null || jerarquiaZonas.Zonas == null || jerarquiaZonas.Zonas.Count == 0)
            {
                LogJerarquiaZonasVacia(idCompania, jerarquiaZonas);
                return new Dictionary<Guid, string>();
            }

            return BuscarNombresZonasEnJerarquia(idsZonasList, jerarquiaZonas.Zonas);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener nombres de zonas",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { ClaveLogIdCompania, idCompania?.ToString() ?? "null" }
                });
            return new Dictionary<Guid, string>();
        }
    }

    private void LogJerarquiaZonasVacia(Guid? idCompania, JerarquiaZonasRespuesta? jerarquiaZonas)
    {
        _loggerEventGrid.Warning("No se encontraron zonas en la jerarquía HTTP", new Dictionary<string, string>
        {
            { ClaveLogIdCompania, idCompania?.ToString() ?? "null" },
            { "JerarquiaNull", (jerarquiaZonas == null).ToString() },
            { "ZonasNull", (jerarquiaZonas?.Zonas == null).ToString() },
            { "TotalZonas", jerarquiaZonas?.Zonas?.Count.ToString() ?? "0" }
        });
    }

    private Dictionary<Guid, string> BuscarNombresZonasEnJerarquia(List<Guid> idsZonasList, List<JerarquiaZonaDto> zonas)
    {
        var nombresDict = new Dictionary<Guid, string>();
        var idsZonasDisponibles = ObtenerTodosIdsZonas(zonas);
        var idsZonasDisponiblesList = idsZonasDisponibles.ToList();
        
        LogIdsZonasDisponibles(idsZonasDisponiblesList);
        
        foreach (var idZona in idsZonasList)
        {
            var nombreZona = BuscarNombreZonaEnJerarquia(zonas, idZona);
            if (!string.IsNullOrWhiteSpace(nombreZona))
            {
                nombresDict[idZona] = nombreZona;
                LogZonaEncontrada(idZona, nombreZona);
            }
            else
            {
                LogZonaNoEncontrada(idZona, idsZonasDisponiblesList);
            }
        }

        LogResumenZonasObtenidas(idsZonasList, nombresDict);
        return nombresDict;
    }

    private void LogIdsZonasDisponibles(List<Guid> idsZonasDisponibles)
    {
        _loggerEventGrid.Info("IDs de zonas disponibles en la jerarquía", new Dictionary<string, string>
        {
            { "TotalZonasDisponibles", idsZonasDisponibles.Count.ToString() },
            { "IdsZonasDisponibles", string.Join(", ", idsZonasDisponibles.Take(10).Select(id => id.ToString())) }
        });
    }

    private void LogZonaEncontrada(Guid idZona, string nombreZona)
    {
        _loggerEventGrid.Info("Zona encontrada en jerarquía", new Dictionary<string, string>
        {
            { ClaveLogIdZona, idZona.ToString() },
            { "NombreZona", nombreZona }
        });
    }

    private void LogZonaNoEncontrada(Guid idZona, List<Guid> idsZonasDisponibles)
    {
        _loggerEventGrid.Warning("Zona no encontrada en jerarquía", new Dictionary<string, string>
        {
            { ClaveLogIdZona, idZona.ToString() },
            { "IdZonaExisteEnJerarquia", idsZonasDisponibles.Contains(idZona).ToString() }
        });
    }

    private void LogResumenZonasObtenidas(List<Guid> idsZonasList, Dictionary<Guid, string> nombresDict)
    {
        _loggerEventGrid.Info("Zonas obtenidas por HTTP", new Dictionary<string, string>
        {
            { "TotalZonasSolicitadas", idsZonasList.Count.ToString() },
            { "TotalZonasEncontradas", nombresDict.Count.ToString() },
            { "ZonasNoEncontradas", (idsZonasList.Count - nombresDict.Count).ToString() },
            { "IdsZonasSolicitadas", string.Join(", ", idsZonasList.Select(id => id.ToString())) }
        });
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
        if (idsLugaresList.Count > 10 || _usuariosGrpcClient == null)
        {
            if (_usuariosGrpcClient == null)
            {
                _loggerEventGrid.Info("Cliente gRPC no disponible, usando HTTP directamente", new Dictionary<string, string>());
            }
            return null;
        }

        try
        {
            _loggerEventGrid.Info("Intentando obtener lugares por gRPC", new Dictionary<string, string>
            {
                { "TotalLugares", idsLugaresList.Count.ToString() }
            });
            
            var nombresPorGrpc = await ObtenerNombresLugaresPorGrpcAsync(idsLugaresList, cancellationToken);
            if (nombresPorGrpc.Count == idsLugaresList.Count)
            {
                _loggerEventGrid.Info("Lugares obtenidos exitosamente por gRPC", new Dictionary<string, string>
                {
                    { "TotalLugaresObtenidos", nombresPorGrpc.Count.ToString() }
                });
                return nombresPorGrpc;
            }
            
            _loggerEventGrid.Warning("gRPC no devolvió todos los lugares solicitados, usando HTTP como fallback", new Dictionary<string, string>
            {
                { "LugaresSolicitados", idsLugaresList.Count.ToString() },
                { "LugaresObtenidos", nombresPorGrpc.Count.ToString() }
            });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning("Error al obtener lugares por gRPC, usando HTTP como fallback", new Dictionary<string, string>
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
        try
        {
            _loggerEventGrid.Info("Obteniendo jerarquía de lugares por HTTP", new Dictionary<string, string>
            {
                { ClaveLogIdCompania, idCompania?.ToString() ?? "null" },
                { "TotalLugaresSolicitados", idsLugaresList.Count.ToString() }
            });
            
            var jerarquiaLugares = await ObtenerJerarquiaLugaresAsync(idCompania, cancellationToken);
            
            if (jerarquiaLugares == null || jerarquiaLugares.Lugares == null || jerarquiaLugares.Lugares.Count == 0)
            {
                LogJerarquiaLugaresVacia(idCompania, jerarquiaLugares);
                return new Dictionary<Guid, string>();
            }

            return BuscarNombresLugaresEnJerarquia(idsLugaresList, jerarquiaLugares.Lugares);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener nombres de lugares",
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
        _loggerEventGrid.Warning("No se encontraron lugares en la jerarquía HTTP", new Dictionary<string, string>
        {
            { ClaveLogIdCompania, idCompania?.ToString() ?? "null" },
            { "JerarquiaNull", (jerarquiaLugares == null).ToString() },
            { "LugaresNull", (jerarquiaLugares?.Lugares == null).ToString() },
            { "TotalLugares", jerarquiaLugares?.Lugares?.Count.ToString() ?? "0" }
        });
    }

    private Dictionary<Guid, string> BuscarNombresLugaresEnJerarquia(List<Guid> idsLugaresList, List<JerarquiaLugarDto> lugares)
    {
        var nombresDict = new Dictionary<Guid, string>();
        var idsLugaresDisponibles = ObtenerTodosIdsLugares(lugares);
        var idsLugaresDisponiblesList = idsLugaresDisponibles.ToList();
        
        LogIdsLugaresDisponibles(idsLugaresDisponiblesList);
        
        foreach (var idLugar in idsLugaresList)
        {
            var nombreLugar = BuscarNombreLugarEnJerarquia(lugares, idLugar);
            if (!string.IsNullOrWhiteSpace(nombreLugar))
            {
                nombresDict[idLugar] = nombreLugar;
                LogLugarEncontrado(idLugar, nombreLugar);
            }
            else
            {
                LogLugarNoEncontrado(idLugar, idsLugaresDisponiblesList);
            }
        }

        LogResumenLugaresObtenidos(idsLugaresList, nombresDict);
        return nombresDict;
    }

    private void LogIdsLugaresDisponibles(List<Guid> idsLugaresDisponibles)
    {
        _loggerEventGrid.Info("IDs de lugares disponibles en la jerarquía", new Dictionary<string, string>
        {
            { "TotalLugaresDisponibles", idsLugaresDisponibles.Count.ToString() },
            { "IdsLugaresDisponibles", string.Join(", ", idsLugaresDisponibles.Take(10).Select(id => id.ToString())) }
        });
    }

    private void LogLugarEncontrado(Guid idLugar, string nombreLugar)
    {
        _loggerEventGrid.Info("Lugar encontrado en jerarquía", new Dictionary<string, string>
        {
            { ClaveLogIdLugar, idLugar.ToString() },
            { "NombreLugar", nombreLugar }
        });
    }

    private void LogLugarNoEncontrado(Guid idLugar, List<Guid> idsLugaresDisponibles)
    {
        _loggerEventGrid.Warning("Lugar no encontrado en jerarquía", new Dictionary<string, string>
        {
            { ClaveLogIdLugar, idLugar.ToString() },
            { "IdLugarExisteEnJerarquia", idsLugaresDisponibles.Contains(idLugar).ToString() }
        });
    }

    private void LogResumenLugaresObtenidos(List<Guid> idsLugaresList, Dictionary<Guid, string> nombresDict)
    {
        _loggerEventGrid.Info("Lugares obtenidos por HTTP", new Dictionary<string, string>
        {
            { "TotalLugaresSolicitados", idsLugaresList.Count.ToString() },
            { "TotalLugaresEncontrados", nombresDict.Count.ToString() },
            { "LugaresNoEncontrados", (idsLugaresList.Count - nombresDict.Count).ToString() },
            { "IdsLugaresSolicitados", string.Join(", ", idsLugaresList.Select(id => id.ToString())) }
        });
    }

    /// <summary>
    /// Obtiene la jerarquía completa de zonas desde la API de usuarios
    /// </summary>
    private async Task<JerarquiaZonasRespuesta?> ObtenerJerarquiaZonasAsync(
        Guid? idCompania,
        CancellationToken cancellationToken)
    {
        if (_httpClient == null)
        {
            _loggerEventGrid.Warning("HttpClient no está configurado para obtener jerarquía de zonas", new Dictionary<string, string>());
            return null;
        }

        // Usar la URL HTTP REST, no la URL gRPC para fallback HTTP
        // gRPC usa puerto 5012, HTTP REST usa puerto 5109
        var usuariosApiUrl = _configuration["Usuarios:BaseUrl"];
        
        if (string.IsNullOrEmpty(usuariosApiUrl))
        {
            _loggerEventGrid.Warning("No se configuró la URL del microservicio de Usuarios", new Dictionary<string, string>());
            return null;
        }

        // Construir la URL del endpoint
        var url = idCompania.HasValue
            ? $"{usuariosApiUrl.TrimEnd('/')}/api/zonas/v1/compania/{idCompania.Value}"
            : $"{usuariosApiUrl.TrimEnd('/')}/api/zonas/v1/compania";

        _loggerEventGrid.Info("Llamando a API HTTP para obtener jerarquía de zonas", new Dictionary<string, string>
        {
            { "Url", url },
            { ClaveLogIdCompania, idCompania?.ToString() ?? "null" },
            { "HttpClientConfigurado", (_httpClient != null).ToString() }
        });

        try
        {
            // Agregar token de autenticación si está disponible
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            AgregarTokenAutenticacion(request);

            var response = await _httpClient!.SendAsync(request, cancellationToken);
            
            _loggerEventGrid.Info("Respuesta HTTP recibida para jerarquía de zonas", new Dictionary<string, string>
            {
                { ClaveLogStatusCode, response.StatusCode.ToString() },
                { "IsSuccessStatusCode", response.IsSuccessStatusCode.ToString() },
                { "Url", url }
            });
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _loggerEventGrid.Warning("Error al obtener jerarquía de zonas", new Dictionary<string, string>
                {
                    { ClaveLogStatusCode, response.StatusCode.ToString() },
                    { "Url", url },
                    { "ErrorContent", errorContent.Length > 500 ? string.Concat(errorContent.AsSpan(0, 500), "...") : errorContent }
                });
                return null;
            }

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            _loggerEventGrid.Info("Contenido HTTP recibido para jerarquía de zonas", new Dictionary<string, string>
            {
                { "ContentLength", content.Length.ToString() },
                { ClaveLogContentPreview, content.Length > 200 ? string.Concat(content.AsSpan(0, 200), "...") : content }
            });
            
            var respuestaApi = JsonSerializer.Deserialize<RespuestaApi<JerarquiaZonasRespuesta>>(content, JsonOptions);
            
            if (respuestaApi?.Data != null)
            {
                _loggerEventGrid.Info("Jerarquía de zonas deserializada exitosamente", new Dictionary<string, string>
                {
                    { "TotalZonas", respuestaApi.Data.Zonas?.Count.ToString() ?? "0" }
                });
            }
            else
            {
                _loggerEventGrid.Warning("No se pudo deserializar la respuesta de jerarquía de zonas", new Dictionary<string, string>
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
                "Error al llamar a la API de usuarios para obtener zonas",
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
    /// Obtiene la jerarquía completa de lugares desde la API de usuarios
    /// </summary>
    private async Task<JerarquiaLugaresRespuesta?> ObtenerJerarquiaLugaresAsync(
        Guid? idCompania,
        CancellationToken cancellationToken)
    {
        if (_httpClient == null)
        {
            _loggerEventGrid.Warning("HttpClient no está configurado para obtener jerarquía de lugares", new Dictionary<string, string>());
            return null;
        }

        // Usar la URL HTTP REST, no la URL gRPC para fallback HTTP
        // gRPC usa puerto 5012, HTTP REST usa puerto 5109
        var usuariosApiUrl = _configuration["Usuarios:BaseUrl"];
        
        if (string.IsNullOrEmpty(usuariosApiUrl))
        {
            _loggerEventGrid.Warning("No se configuró la URL del microservicio de Usuarios", new Dictionary<string, string>());
            return null;
        }

        // Construir la URL del endpoint
        var url = idCompania.HasValue
            ? $"{usuariosApiUrl.TrimEnd('/')}/api/lugares/v1/compania/{idCompania.Value}"
            : $"{usuariosApiUrl.TrimEnd('/')}/api/lugares/v1/compania";

        _loggerEventGrid.Info("Llamando a API HTTP para obtener jerarquía de lugares", new Dictionary<string, string>
        {
            { "Url", url },
            { ClaveLogIdCompania, idCompania?.ToString() ?? "null" },
            { "HttpClientConfigurado", (_httpClient != null).ToString() }
        });

        try
        {
            // Agregar token de autenticación si está disponible
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            AgregarTokenAutenticacion(request);

            var response = await _httpClient!.SendAsync(request, cancellationToken);
            
            _loggerEventGrid.Info("Respuesta HTTP recibida para jerarquía de lugares", new Dictionary<string, string>
            {
                { ClaveLogStatusCode, response.StatusCode.ToString() },
                { "IsSuccessStatusCode", response.IsSuccessStatusCode.ToString() },
                { "Url", url }
            });
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _loggerEventGrid.Warning("Error al obtener jerarquía de lugares", new Dictionary<string, string>
                {
                    { ClaveLogStatusCode, response.StatusCode.ToString() },
                    { "Url", url },
                    { "ErrorContent", errorContent.Length > 500 ? string.Concat(errorContent.AsSpan(0, 500), "...") : errorContent }
                });
                return null;
            }

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            _loggerEventGrid.Info("Contenido HTTP recibido para jerarquía de lugares", new Dictionary<string, string>
            {
                { "ContentLength", content.Length.ToString() },
                { ClaveLogContentPreview, content.Length > 200 ? string.Concat(content.AsSpan(0, 200), "...") : content }
            });
            
            var respuestaApi = JsonSerializer.Deserialize<RespuestaApi<JerarquiaLugaresRespuesta>>(content, JsonOptions);
            
            if (respuestaApi?.Data != null)
            {
                _loggerEventGrid.Info("Jerarquía de lugares deserializada exitosamente", new Dictionary<string, string>
                {
                    { "TotalLugares", respuestaApi.Data.Lugares?.Count.ToString() ?? "0" }
                });
            }
            else
            {
                _loggerEventGrid.Warning("No se pudo deserializar la respuesta de jerarquía de lugares", new Dictionary<string, string>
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
                "Error al llamar a la API de usuarios para obtener lugares",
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
        foreach (var zona in zonas)
        {
            if (zona.IdZona == idZona)
            {
                return zona.NombreZona;
            }

            // Buscar recursivamente en los hijos
            if (zona.Hijos != null && zona.Hijos.Count > 0)
            {
                var nombreEnHijos = BuscarNombreZonaEnJerarquia(zona.Hijos, idZona);
                if (!string.IsNullOrWhiteSpace(nombreEnHijos))
                {
                    return nombreEnHijos;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Busca recursivamente el nombre de un lugar en la jerarquía
    /// </summary>
    private static string? BuscarNombreLugarEnJerarquia(List<JerarquiaLugarDto> lugares, Guid idLugar)
    {
        foreach (var lugar in lugares)
        {
            if (lugar.IdLugar == idLugar)
            {
                return lugar.NombreLugar;
            }

            // Buscar recursivamente en los hijos
            if (lugar.Hijos != null && lugar.Hijos.Count > 0)
            {
                var nombreEnHijos = BuscarNombreLugarEnJerarquia(lugar.Hijos, idLugar);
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
        var ids = new HashSet<Guid>();
        foreach (var zona in zonas)
        {
            ids.Add(zona.IdZona);
            if (zona.Hijos != null && zona.Hijos.Count > 0)
            {
                var idsHijos = ObtenerTodosIdsZonas(zona.Hijos);
                foreach (var id in idsHijos)
                {
                    ids.Add(id);
                }
            }
        }
        return ids;
    }

    /// <summary>
    /// Obtiene todos los IDs de lugares disponibles en la jerarquía (para debugging)
    /// </summary>
    private static HashSet<Guid> ObtenerTodosIdsLugares(List<JerarquiaLugarDto> lugares)
    {
        var ids = new HashSet<Guid>();
        foreach (var lugar in lugares)
        {
            ids.Add(lugar.IdLugar);
            if (lugar.Hijos != null && lugar.Hijos.Count > 0)
            {
                var idsHijos = ObtenerTodosIdsLugares(lugar.Hijos);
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
