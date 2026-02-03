using System.Net.Http;
using System.Text.Json;
using Grpc.Core;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Usuarios;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioUsuarios
/// Usa exclusivamente gRPC para comunicarse con el microservicio de Usuarios
/// </summary>
public class ServicioUsuarios : IServicioUsuarios
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogIdCompania = "IdCompania";
    private const string ClaveLogIdZona = "IdZona";
    private const string ClaveLogIdLugar = "IdLugar";
    private const string ClaveLogIdUsuario = "IdUsuario";
    private const string ClaveLogContentPreview = "ContentPreview";
    private const string ClaveLogStatusCode = "StatusCode";
    
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };
    
    private readonly IUsuariosGrpcClient _usuariosGrpcClient;
    private readonly UsuariosGrpc.UsuariosGrpcClient _usuariosGrpcClientDirecto;
    private readonly ILoggerPort _loggerEventGrid;

    public ServicioUsuarios(
        IUsuariosGrpcClient usuariosGrpcClient,
        UsuariosGrpc.UsuariosGrpcClient usuariosGrpcClientDirecto,
        ILoggerPort loggerEventGrid)
    {
        _usuariosGrpcClient = usuariosGrpcClient ?? throw new ArgumentNullException(nameof(usuariosGrpcClient));
        _usuariosGrpcClientDirecto = usuariosGrpcClientDirecto ?? throw new ArgumentNullException(nameof(usuariosGrpcClientDirecto));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<string?> ObtenerNombreZonaAsync(
        Guid idZona,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var zona = await _usuariosGrpcClient.ObtenerZonaPorIdAsync(idZona, cancellationToken);
            return zona.NombreZona;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener zona por gRPC", ex, new Dictionary<string, string>
            {
                { ClaveLogIdZona, idZona.ToString() },
                { ClaveLogMensaje, ex.Message }
            });
            throw;
        }
    }

    public async Task<string?> ObtenerNombreLugarAsync(
        Guid idLugar,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var lugar = await _usuariosGrpcClient.ObtenerLugarPorIdAsync(idLugar, cancellationToken);
            return lugar.NombreLugar;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener lugar por gRPC", ex, new Dictionary<string, string>
            {
                { ClaveLogIdLugar, idLugar.ToString() },
                { ClaveLogMensaje, ex.Message }
            });
            throw;
        }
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

        return await ObtenerNombresZonasPorGrpcAsync(idsZonasList, cancellationToken);
    }

    private async Task<Dictionary<Guid, string>> ObtenerNombresZonasPorGrpcAsync(
        List<Guid> idsZonasList,
        CancellationToken cancellationToken)
    {
        var nombresDict = new Dictionary<Guid, string>();

        foreach (var idZona in idsZonasList)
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

        return await ObtenerNombresLugaresPorGrpcAsync(idsLugaresList, cancellationToken);
    }

    private async Task<Dictionary<Guid, string>> ObtenerNombresLugaresPorGrpcAsync(
        List<Guid> idsLugaresList,
        CancellationToken cancellationToken)
    {
        var nombresDict = new Dictionary<Guid, string>();

        foreach (var idLugar in idsLugaresList)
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

    /// <summary>
    /// Obtiene información de múltiples usuarios/vendedores por sus IDs mediante gRPC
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

        var usuariosDict = new Dictionary<Guid, (string?, string?)>();

        // Consultar cada usuario individualmente usando gRPC
        var tareasUsuarios = idsUsuariosList.Select(async idUsuario =>
            await ObtenerInformacionUsuarioPorGrpcAsync(idUsuario, cancellationToken));

        var resultados = await Task.WhenAll(tareasUsuarios);
        foreach (var (idUsuario, info) in resultados)
        {
            usuariosDict[idUsuario] = info;
        }

        LogResumenUsuariosObtenidos(idsUsuariosList, usuariosDict);
        return usuariosDict;
    }

    private async Task<(Guid idUsuario, (string? nombreCompleto, string? numeroIdentificacion) info)> ObtenerInformacionUsuarioPorGrpcAsync(
        Guid idUsuario,
        CancellationToken cancellationToken)
    {
        try
        {
            var solicitud = new ObtenerPorIdSolicitud
            {
                IdUsuario = idUsuario.ToString()
            };

            var respuesta = await _usuariosGrpcClientDirecto.ObtenerPorIdAsync(solicitud, cancellationToken: cancellationToken);

            if (respuesta == null)
            {
                _loggerEventGrid.Warning("Usuario no encontrado por gRPC", new Dictionary<string, string>
                {
                    { ClaveLogIdUsuario, idUsuario.ToString() }
                });
                return (idUsuario, ((string?)null, (string?)null));
            }

            var nombreCompleto = !string.IsNullOrWhiteSpace(respuesta.Nombre) && !string.IsNullOrWhiteSpace(respuesta.Apellido)
                ? $"{respuesta.Nombre} {respuesta.Apellido}".Trim()
                : null;

            var numeroIdentificacion = !string.IsNullOrWhiteSpace(respuesta.Documento)
                ? respuesta.Documento
                : null;

            _loggerEventGrid.Info("Usuario obtenido exitosamente por gRPC", new Dictionary<string, string>
            {
                { ClaveLogIdUsuario, idUsuario.ToString() },
                { "NombreCompleto", nombreCompleto ?? "null" },
                { "Identificacion", numeroIdentificacion ?? "null" }
            });

            return (idUsuario, (nombreCompleto, numeroIdentificacion));
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            _loggerEventGrid.Error(
                "Error al obtener información de usuario",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdUsuario, idUsuario.ToString() },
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
            
            if (respuestaConStatus?.Status == false)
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
            
            var respuestaApi = JsonSerializer.Deserialize<RespuestaApi<UsuarioDtoConIdentificacion>>(content, JsonOptions);
            
            if (respuestaApi?.Data != null)
            {
                _loggerEventGrid.Info("Datos de usuario deserializados correctamente", new Dictionary<string, string>
                {
                    { ClaveLogIdUsuario, idUsuario.ToString() },
                    { "NombreCompleto", respuestaApi.Data.NombreCompleto ?? "null" },
                    { "Nombre", respuestaApi.Data.Nombre ?? "null" },
                    { "Apellido", respuestaApi.Data.Apellido ?? "null" },
                    { "Identificacion", respuestaApi.Data.Identificacion ?? respuestaApi.Data.Documento ?? "null" }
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
                "Error al obtener información de usuario por gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdUsuario, idUsuario.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
        }
        
        return (idUsuario, ((string?)null, (string?)null));
    }
    
    private static string ExtraerMensajeErrorDesdeRespuesta(RespuestaApiConStatus respuesta, string contenidoCompleto)
    {
        if (respuesta.Error.HasValue && respuesta.Error.Value.ValueKind == JsonValueKind.Object)
        {
            var mensajeDesdeError = ExtraerMensajeDesdeErrorElement(respuesta.Error.Value);
            if (!string.IsNullOrWhiteSpace(mensajeDesdeError))
            {
                return mensajeDesdeError;
            }
        }
        
        if (!string.IsNullOrWhiteSpace(respuesta.Message))
        {
            return respuesta.Message;
        }
        
        return contenidoCompleto.Length > 500 ? string.Concat(contenidoCompleto.AsSpan(0, 500), "...") : contenidoCompleto;
    }

    private static string? ExtraerMensajeDesdeErrorElement(JsonElement errorElement)
    {
        if (errorElement.TryGetProperty("message", out var messageElement))
        {
            var mensaje = messageElement.GetString();
            if (!string.IsNullOrWhiteSpace(mensaje))
            {
                return mensaje;
            }
        }
        
        if (errorElement.TryGetProperty("errors", out var errorsElement) && 
            errorsElement.ValueKind == JsonValueKind.Object &&
            errorsElement.TryGetProperty("error", out var errorArray) && 
            errorArray.ValueKind == JsonValueKind.Array && 
            errorArray.GetArrayLength() > 0)
        {
            return errorArray[0].GetString();
        }
        
        return null;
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

    // DTO local para compatibilidad con código entrante que espera Identificacion
    private sealed class UsuarioDtoConIdentificacion
    {
        [System.Text.Json.Serialization.JsonPropertyName("idUsuario")]
        public Guid IdUsuario { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("correo")]
        public string? Correo { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("nombre")]
        public string? Nombre { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("apellido")]
        public string? Apellido { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("nombreCompleto")]
        public string? NombreCompleto { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("identificacion")]
        public string? Identificacion { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("documento")]
        public string? Documento { get; set; }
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
        UsuarioDtoConIdentificacion usuario)
    {
        var nombreCompleto = !string.IsNullOrWhiteSpace(usuario.NombreCompleto)
            ? usuario.NombreCompleto
            : (!string.IsNullOrWhiteSpace(usuario.Nombre) && !string.IsNullOrWhiteSpace(usuario.Apellido)
                ? $"{usuario.Nombre} {usuario.Apellido}".Trim()
                : null);
        
        // Usar Identificacion o Documento como fallback
        var identificacion = !string.IsNullOrWhiteSpace(usuario.Identificacion) 
            ? usuario.Identificacion 
            : usuario.Documento;
        
        LogUsuarioObtenidoExitosamente(idUsuario, nombreCompleto, identificacion);
        
        return (idUsuario, (nombreCompleto, identificacion));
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

    private void LogRespuestaSinDatos(Guid idUsuario, RespuestaApi<UsuarioDtoConIdentificacion>? respuestaApi)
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
        _loggerEventGrid.Info("Información de usuarios obtenida por gRPC", new Dictionary<string, string>
        {
            { "TotalUsuariosSolicitados", idsUsuariosList.Count.ToString() },
            { "TotalUsuariosObtenidos", usuariosDict.Count.ToString() },
            { "UsuariosConNombre", usuariosDict.Count(kvp => !string.IsNullOrWhiteSpace(kvp.Value.Item1)).ToString() },
            { "UsuariosConIdentificacion", usuariosDict.Count(kvp => !string.IsNullOrWhiteSpace(kvp.Value.Item2)).ToString() }
        });
    }
}
