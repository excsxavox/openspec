using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.CasosDeUso;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Api.PuntosFinales.Autenticacion.v1;

/// <summary>
/// Controlador principal de Autenticación - API REST para el cliente Angular
/// </summary>
[ApiController]
[Route("api/autenticacion/v1")]
[Produces("application/json")]
public class AutenticacionControlador : ControllerBase
{
    private const string MensajeErrorInterno = "Error interno del servidor";
    private const string CodigoErrorInterno = "ERROR_INTERNO";
    private const string AccionValidarCorreo = "ValidarCorreo";
    private const string AccionRefrescarToken = "RefrescarToken";
    private const string AccionCerrarSesion = "CerrarSesion";
    private const string AccionDevolucionLlamada = "DevolucionLlamada";
    private const string ClaveAccion = "Accion";
    private const string ClaveResultado = "Resultado";
    private const string ValorExitoso = "Exitoso";
    private const string ClaveTraceId = "TraceId";
    
    private readonly ValidarCorreoCasoDeUso _validarCorreoCasoDeUso;
    private readonly DevolucionLlamadaCasoDeUso _devolucionLlamadaCasoDeUso;
    private readonly RefrescarTokenCasoDeUso _refrescarTokenCasoDeUso;
    private readonly CerrarSesionCasoDeUso _cerrarSesionCasoDeUso;
    private readonly ILogger<AutenticacionControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;

    public AutenticacionControlador(
        ValidarCorreoCasoDeUso validarCorreoCasoDeUso,
        DevolucionLlamadaCasoDeUso devolucionLlamadaCasoDeUso,
        RefrescarTokenCasoDeUso refrescarTokenCasoDeUso,
        CerrarSesionCasoDeUso cerrarSesionCasoDeUso,
        ILogger<AutenticacionControlador> logger,
        ILoggerPort loggerEventGrid)
    {
        _validarCorreoCasoDeUso = validarCorreoCasoDeUso;
        _devolucionLlamadaCasoDeUso = devolucionLlamadaCasoDeUso;
        _refrescarTokenCasoDeUso = refrescarTokenCasoDeUso;
        _cerrarSesionCasoDeUso = cerrarSesionCasoDeUso;
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
    }

    /// <summary>
    /// Endpoint principal: Valida un correo y genera URL de autenticación OAuth
    /// </summary>
    /// <param name="solicitud">Correo electrónico a validar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>URL de autenticación OAuth según tipo de usuario</returns>
    /// <response code="200">Correo válido, retorna URL OAuth</response>
    /// <response code="400">Correo inválido o formato incorrecto</response>
    /// <response code="404">Usuario no encontrado</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpPost("validar-correo")]
    [ProducesResponseType(typeof(RespuestaApi<ValidarCorreoRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ValidarCorreo(
        [FromBody] ValidarCorreoSolicitud solicitud,
        CancellationToken cancellationToken)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var ip = HttpContext.Connection.RemoteIpAddress;
                _logger.LogInformation(
                    "Solicitud de validación de correo recibida desde: {IP}",
                    ip);
            }

            _loggerEventGrid.Info("Intento de validación de correo", new Dictionary<string, string>
            {
                { ClaveAccion, AccionValidarCorreo },
                { "CorreoHash", solicitud.Correo?.GetHashCode().ToString() ?? "null" }
            });

            var resultado = await _validarCorreoCasoDeUso.EjecutarAsync(solicitud, cancellationToken);

            _loggerEventGrid.Info("Correo validado exitosamente", new Dictionary<string, string>
            {
                { ClaveAccion, AccionValidarCorreo },
                { ClaveResultado, ValorExitoso }
            });

            return this.Ok(resultado, "Correo validado correctamente");
        }
        catch (UsuarioNoEncontradoExcepcion ex)
        {
            _logger.LogWarning(ex, "Usuario no encontrado");
            
            _loggerEventGrid.Warning("Usuario no encontrado en validación de correo", new Dictionary<string, string>
            {
                { ClaveAccion, AccionValidarCorreo },
                { "Error", "UsuarioNoEncontrado" }
            });
            
            return this.NotFound(ex.Message, new List<string> { "USUARIO_NO_ENCONTRADO", HttpContext.TraceIdentifier });
        }
        catch (ValidacionDominioExcepcion ex)
        {
            _logger.LogWarning(ex, "Error de validación");
            
            _loggerEventGrid.Warning("Validación de dominio fallida", new Dictionary<string, string>
            {
                { ClaveAccion, AccionValidarCorreo },
                { "Error", "ValidacionDominio" },
                { "Mensaje", ex.Message }
            });
            
            return this.BadRequest(ex.Message, new List<string> { "VALIDACION_FALLIDA", HttpContext.TraceIdentifier });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al validar correo");
            
            _loggerEventGrid.Error("Error inesperado en validación de correo", ex, new Dictionary<string, string>
            {
                { ClaveAccion, AccionValidarCorreo },
                { ClaveTraceId, HttpContext.TraceIdentifier }
            });
            
            return this.InternalServerError(MensajeErrorInterno, new List<string> { CodigoErrorInterno, HttpContext.TraceIdentifier });
        }
    }

    /// <summary>
    /// Endpoint de salud para verificar el estado del servicio
    /// </summary>
    [HttpGet("health")]
    [ProducesResponseType(typeof(RespuestaApi<object>), StatusCodes.Status200OK)]
    public IActionResult Health()
    {
        var servicioNombre = Assembly.GetEntryAssembly()?.GetName().Name ?? "Desconocido";
        var endpoint = HttpContext.Request.Path.Value ?? "/";

        _loggerEventGrid.Info("Health check ejecutado", new Dictionary<string, string>
        {
            { "Servicio", servicioNombre },
            { "Endpoint", endpoint }
        });

        return this.Ok(new
        {
            servicio = servicioNombre,
            estado = "operativo",
            timestamp = DateTime.UtcNow
        }, "Servicio operativo");
    }

    /// <summary>
    /// Callback OAuth: Procesa la devolución de llamada después de autenticación con Microsoft
    /// </summary>
    /// <param name="solicitud">Código y state de OAuth</param>
    /// <returns>Tokens JWT propios (access y refresh)</returns>
    /// <response code="200">Autenticación exitosa, retorna tokens</response>
    /// <response code="400">State inválido o código incorrecto</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpPost("callback")]
    [ProducesResponseType(typeof(RespuestaApi<TokenRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DevolucionLlamada(
        [FromBody] DevolucionLlamadaSolicitud solicitud)
    {
        try
        {
            // ===== CAPTURAR DATOS HTTP =====
            var ipOrigen = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var userAgent = HttpContext.Request.Headers.UserAgent.ToString();
            var correlationId = HttpContext.TraceIdentifier;

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Callback OAuth recibido desde: {IP} - UserAgent: {UserAgent}",
                    ipOrigen,
                    userAgent);
            }

            _loggerEventGrid.Info("Callback OAuth recibido", new Dictionary<string, string>
            {
                { ClaveAccion, AccionDevolucionLlamada },
                { "TieneCode", (!string.IsNullOrEmpty(solicitud.Code)).ToString() },
                { "TieneState", (!string.IsNullOrEmpty(solicitud.State)).ToString() },
                { "IpOrigen", ipOrigen },
                { "CorrelationId", correlationId }
            });

            // ===== EJECUTAR CASO DE USO CON DATOS HTTP =====
            var resultado = await _devolucionLlamadaCasoDeUso.EjecutarAsync(
                solicitud,
                ipOrigen,
                userAgent,
                correlationId);

            if (!resultado.EsExitoso)
            {
                _loggerEventGrid.Warning("Callback OAuth fallido", new Dictionary<string, string>
                {
                    { ClaveAccion, AccionDevolucionLlamada },
                    { "Errores", string.Join(", ", resultado.Errores) }
                });

                return this.BadRequest(
                    string.Join(", ", resultado.Errores),
                    new List<string> { "CALLBACK_FALLIDO", HttpContext.TraceIdentifier });
            }

            _loggerEventGrid.Info("Autenticación OAuth exitosa", new Dictionary<string, string>
            {
                { ClaveAccion, AccionDevolucionLlamada },
                { ClaveResultado, ValorExitoso }
            });

            return this.Ok(resultado.Valor!, "Autenticación exitosa");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error en callback OAuth");

            _loggerEventGrid.Error("Error en callback OAuth", ex, new Dictionary<string, string>
            {
                { ClaveAccion, AccionDevolucionLlamada },
                { ClaveTraceId, HttpContext.TraceIdentifier }
            });

            return this.InternalServerError(MensajeErrorInterno, new List<string> { CodigoErrorInterno, HttpContext.TraceIdentifier });
        }
    }

    /// <summary>
    /// Refresca un access token usando un refresh token válido
    /// </summary>
    /// <param name="solicitud">Refresh token</param>
    /// <returns>Nuevos tokens JWT (access y refresh)</returns>
    /// <response code="200">Token refrescado exitosamente</response>
    /// <response code="400">Refresh token inválido o expirado</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpPost("refrescar-token")]
    [ProducesResponseType(typeof(RespuestaApi<TokenRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RefrescarToken(
        [FromBody] RefrescarTokenSolicitud solicitud)
    {
        try
        {
            // ===== CAPTURAR DATOS HTTP =====
            var ipOrigen = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var userAgent = HttpContext.Request.Headers.UserAgent.ToString();
            var correlationId = HttpContext.TraceIdentifier;

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Solicitud de refresco de token desde IP: {IP}", ipOrigen);
            }

            _loggerEventGrid.Info("Intento de refresco de token", new Dictionary<string, string>
            {
                { ClaveAccion, AccionRefrescarToken },
                { "IpOrigen", ipOrigen },
                { "CorrelationId", correlationId }
            });

            // ===== EJECUTAR CASO DE USO CON DATOS HTTP =====
            var resultado = await _refrescarTokenCasoDeUso.EjecutarAsync(
                solicitud,
                ipOrigen,
                userAgent,
                correlationId);

            if (!resultado.EsExitoso)
            {
                _loggerEventGrid.Warning("Refresco de token fallido", new Dictionary<string, string>
                {
                    { ClaveAccion, AccionRefrescarToken },
                    { "Errores", string.Join(", ", resultado.Errores) }
                });

                return this.BadRequest(
                    string.Join(", ", resultado.Errores),
                    new List<string> { "REFRESH_FALLIDO", HttpContext.TraceIdentifier });
            }

            _loggerEventGrid.Info("Token refrescado exitosamente", new Dictionary<string, string>
            {
                { ClaveAccion, AccionRefrescarToken },
                { ClaveResultado, ValorExitoso }
            });

            return this.Ok(resultado.Valor!, "Token refrescado exitosamente");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al refrescar token");

            _loggerEventGrid.Error("Error al refrescar token", ex, new Dictionary<string, string>
            {
                { ClaveAccion, AccionRefrescarToken },
                { ClaveTraceId, HttpContext.TraceIdentifier }
            });

            return this.InternalServerError(MensajeErrorInterno, new List<string> { CodigoErrorInterno, HttpContext.TraceIdentifier });
        }
    }

    /// <summary>
    /// Cierra sesión invalidando tokens y finalizando la sesión
    /// Requiere autenticación JWT válida
    /// </summary>
    /// <returns>Confirmación de cierre de sesión</returns>
    /// <response code="200">Sesión cerrada exitosamente</response>
    /// <response code="401">No autenticado</response>
    /// <response code="500">Error interno del servidor</response>
    [Authorize]
    [HttpPost("cerrar-sesion")]
    [ProducesResponseType(typeof(RespuestaApi<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CerrarSesion()
    {
        try
        {
            // ===== CAPTURAR DATOS HTTP =====
            var ipOrigen = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var userAgent = HttpContext.Request.Headers.UserAgent.ToString();
            var correlationId = HttpContext.TraceIdentifier;

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Solicitud de cierre de sesión desde IP: {IP}", ipOrigen);
            }

            _loggerEventGrid.Info("Intento de cierre de sesión", new Dictionary<string, string>
            {
                { ClaveAccion, AccionCerrarSesion },
                { "IpOrigen", ipOrigen },
                { "CorrelationId", correlationId }
            });

            // ===== EJECUTAR CASO DE USO CON CLAIMS DEL USUARIO AUTENTICADO =====
            var resultado = await _cerrarSesionCasoDeUso.EjecutarAsync(
                User,
                ipOrigen,
                userAgent,
                correlationId);

            if (!resultado.EsExitoso)
            {
                _loggerEventGrid.Warning("Cierre de sesión fallido", new Dictionary<string, string>
                {
                    { ClaveAccion, AccionCerrarSesion },
                    { "Errores", string.Join(", ", resultado.Errores) }
                });

                return this.BadRequest(
                    string.Join(", ", resultado.Errores),
                    new List<string> { "LOGOUT_FALLIDO", HttpContext.TraceIdentifier });
            }

            _loggerEventGrid.Info("Sesión cerrada exitosamente", new Dictionary<string, string>
            {
                { ClaveAccion, AccionCerrarSesion },
                { ClaveResultado, ValorExitoso }
            });

            return this.Ok(resultado.Valor, "Sesión cerrada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Acceso no autorizado al cerrar sesión");

            _loggerEventGrid.Warning("Acceso no autorizado al cerrar sesión", new Dictionary<string, string>
            {
                { ClaveAccion, AccionCerrarSesion },
                { "Error", "NoAutorizado" }
            });

            return this.BadRequest("Token inválido o no proporcionado", new List<string> { "NO_AUTORIZADO", HttpContext.TraceIdentifier });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cerrar sesión");

            _loggerEventGrid.Error("Error al cerrar sesión", ex, new Dictionary<string, string>
            {
                { ClaveAccion, AccionCerrarSesion },
                { ClaveTraceId, HttpContext.TraceIdentifier }
            });

            return this.InternalServerError(MensajeErrorInterno, new List<string> { CodigoErrorInterno, HttpContext.TraceIdentifier });
        }
    }
}
