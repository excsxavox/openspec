using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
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
                    { "IdZona", idZona.ToString() },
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
                    { "IdLugar", idLugar.ToString() },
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
        var idsZonasList = idsZonas.Where(id => id != Guid.Empty).Distinct().ToList();
        
        if (idsZonasList.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        // Si hay pocas zonas y gRPC está disponible, usar gRPC (más eficiente)
        if (idsZonasList.Count <= 10 && _usuariosGrpcClient != null)
        {
            try
            {
                var nombresPorGrpc = await ObtenerNombresZonasPorGrpcAsync(idsZonasList, cancellationToken);
                if (nombresPorGrpc.Count == idsZonasList.Count)
                {
                    return nombresPorGrpc;
                }
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Warning("Error al obtener zonas por gRPC, usando HTTP", new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            }
        }

        // Fallback a HTTP para obtener jerarquía completa
        try
        {
            // Obtener la jerarquía completa de zonas desde la API de usuarios
            var jerarquiaZonas = await ObtenerJerarquiaZonasAsync(idCompania, cancellationToken);
            
            if (jerarquiaZonas == null || jerarquiaZonas.Zonas == null || jerarquiaZonas.Zonas.Count == 0)
            {
                _loggerEventGrid.Warning("No se encontraron zonas en la jerarquía", new Dictionary<string, string>
                {
                    { ClaveLogIdCompania, idCompania?.ToString() ?? "null" }
                });
                return new Dictionary<Guid, string>();
            }

            // Buscar los nombres de las zonas solicitadas en la jerarquía
            var nombresDict = new Dictionary<Guid, string>();
            
            foreach (var idZona in idsZonasList)
            {
                var nombreZona = BuscarNombreZonaEnJerarquia(jerarquiaZonas.Zonas, idZona);
                if (!string.IsNullOrWhiteSpace(nombreZona))
                {
                    nombresDict[idZona] = nombreZona;
                }
            }

            return nombresDict;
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

    public async Task<Dictionary<Guid, string>> ObtenerNombresLugaresAsync(
        IEnumerable<Guid> idsLugares,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        var idsLugaresList = idsLugares.Where(id => id != Guid.Empty).Distinct().ToList();
        
        if (idsLugaresList.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        // Si hay pocos lugares y gRPC está disponible, usar gRPC (más eficiente)
        if (idsLugaresList.Count <= 10 && _usuariosGrpcClient != null)
        {
            try
            {
                var nombresPorGrpc = await ObtenerNombresLugaresPorGrpcAsync(idsLugaresList, cancellationToken);
                if (nombresPorGrpc.Count == idsLugaresList.Count)
                {
                    return nombresPorGrpc;
                }
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Warning("Error al obtener lugares por gRPC, usando HTTP", new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            }
        }

        // Fallback a HTTP para obtener jerarquía completa
        try
        {
            // Obtener la jerarquía completa de lugares desde la API de usuarios
            var jerarquiaLugares = await ObtenerJerarquiaLugaresAsync(idCompania, cancellationToken);
            
            if (jerarquiaLugares == null || jerarquiaLugares.Lugares == null || jerarquiaLugares.Lugares.Count == 0)
            {
                _loggerEventGrid.Warning("No se encontraron lugares en la jerarquía", new Dictionary<string, string>
                {
                    { ClaveLogIdCompania, idCompania?.ToString() ?? "null" }
                });
                return new Dictionary<Guid, string>();
            }

            // Buscar los nombres de los lugares solicitados en la jerarquía
            var nombresDict = new Dictionary<Guid, string>();
            
            foreach (var idLugar in idsLugaresList)
            {
                var nombreLugar = BuscarNombreLugarEnJerarquia(jerarquiaLugares.Lugares, idLugar);
                if (!string.IsNullOrWhiteSpace(nombreLugar))
                {
                    nombresDict[idLugar] = nombreLugar;
                }
            }

            return nombresDict;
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

        try
        {
            // Agregar token de autenticación si está disponible
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            AgregarTokenAutenticacion(request);

            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                _loggerEventGrid.Warning("Error al obtener jerarquía de zonas", new Dictionary<string, string>
                {
                    { "StatusCode", response.StatusCode.ToString() },
                    { "Url", url }
                });
                return null;
            }

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var respuestaApi = JsonSerializer.Deserialize<RespuestaApi<JerarquiaZonasRespuesta>>(content, JsonOptions);
            
            return respuestaApi?.Datos;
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

        try
        {
            // Agregar token de autenticación si está disponible
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            AgregarTokenAutenticacion(request);

            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                _loggerEventGrid.Warning("Error al obtener jerarquía de lugares", new Dictionary<string, string>
                {
                    { "StatusCode", response.StatusCode.ToString() },
                    { "Url", url }
                });
                return null;
            }

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var respuestaApi = JsonSerializer.Deserialize<RespuestaApi<JerarquiaLugaresRespuesta>>(content, JsonOptions);
            
            return respuestaApi?.Datos;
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
    /// Agrega el token de autenticación del contexto HTTP actual a la solicitud
    /// </summary>
    private void AgregarTokenAutenticacion(HttpRequestMessage request)
    {
        if (_httpContextAccessor?.HttpContext?.Request?.Headers != null)
        {
            var authorizationHeader = _httpContextAccessor.HttpContext.Request.Headers.Authorization.FirstOrDefault();
            if (!string.IsNullOrEmpty(authorizationHeader))
            {
                request.Headers.Add("Authorization", authorizationHeader);
            }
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
                    { "IdZona", idZona.ToString() },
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
                    { "IdLugar", idLugar.ToString() },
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

    // DTOs para deserializar las respuestas de la API de usuarios
    private sealed record RespuestaApi<T>(T? Datos, bool Exito, string? Mensaje, List<string>? Errores);
    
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
