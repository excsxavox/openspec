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
    private const string MensajeErrorInterno = "Ocurrió un error inesperado. Contacte con soporte.";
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

    /// <summary>
    /// Constructor del controlador de autenticación
    /// </summary>
    /// <param name="validarCorreoCasoDeUso">Caso de uso para validar correo electrónico</param>
    /// <param name="devolucionLlamadaCasoDeUso">Caso de uso para procesar callback OAuth</param>
    /// <param name="refrescarTokenCasoDeUso">Caso de uso para refrescar tokens</param>
    /// <param name="cerrarSesionCasoDeUso">Caso de uso para cerrar sesión</param>
    /// <param name="logger">Logger para registro de eventos</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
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
    /// Valida un correo electrónico y genera la URL de autenticación OAuth correspondiente.
    /// </summary>
    /// <remarks>
    /// Este es el endpoint principal del flujo de autenticación. Valida que el correo electrónico exista
    /// en el sistema y retorna la URL de autenticación OAuth de Microsoft según el tipo de usuario.
    /// 
    /// Flujo:
    /// 1. Se valida el formato del correo electrónico
    /// 2. Se busca el usuario en el sistema vía gRPC
    /// 3. Se determina el tipo de usuario (interno/externo)
    /// 4. Se genera la URL OAuth apropiada con los parámetros necesarios
    /// 5. Se retorna la URL para que el cliente redirija al usuario
    /// 
    /// La URL generada incluye parámetros de seguridad como state (CSRF protection) y redirect_uri.
    /// </remarks>
    /// <param name="solicitud">Solicitud con el correo electrónico a validar (ValidarCorreoSolicitud). Debe incluir:
    /// - Correo (string requerido): Dirección de correo electrónico a validar. Debe tener formato válido de email.
    /// </param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Correo validado correctamente"
    /// - data: ValidarCorreoRespuesta con:
    ///   - UrlAutenticacion (string): URL completa de autenticación OAuth de Microsoft para redirigir al usuario
    ///   - Tipo (string): Tipo de usuario ("Interno" o "Externo")
    ///   - Correo (string): Correo electrónico validado
    ///   - ExpiraEn (int): Tiempo de expiración en segundos para la URL generada
    /// - errors: null
    /// </returns>
    /// <response code="200">Correo válido, retorna URL OAuth. Retorna RespuestaApi con ValidarCorreoRespuesta en la propiedad data, incluyendo la URL de autenticación OAuth de Microsoft.</response>
    /// <response code="400">Correo inválido o formato incorrecto. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 400
    /// - message: Mensaje descriptivo del error de validación
    /// - data: null
    /// - errors: Lista con códigos de error ["VALIDACION_FALLIDA", TraceId]
    /// </response>
    /// <response code="404">Usuario no encontrado. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 404
    /// - message: Mensaje descriptivo indicando que el usuario no existe
    /// - data: null
    /// - errors: Lista con códigos de error ["USUARIO_NO_ENCONTRADO", TraceId]
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error interno del servidor"
    /// - data: null
    /// - errors: Lista con códigos de error ["ERROR_INTERNO", TraceId]
    /// </response>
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
        catch (UsuarioNoEncontradoException ex)
        {
            _logger.LogWarning(ex, "Usuario no encontrado");
            
            _loggerEventGrid.Warning("Usuario no encontrado en validación de correo", new Dictionary<string, string>
            {
                { ClaveAccion, AccionValidarCorreo },
                { "Error", "UsuarioNoEncontrado" }
            });
            
            return this.NotFound(MensajeErrorInterno, new List<string> { "USUARIO_NO_ENCONTRADO", HttpContext.TraceIdentifier });
        }
        catch (ValidacionDominioException ex)
        {
            _logger.LogWarning(ex, "Error de validación");
            
            _loggerEventGrid.Warning("Validación de dominio fallida", new Dictionary<string, string>
            {
                { ClaveAccion, AccionValidarCorreo },
                { "Error", "ValidacionDominio" },
                { "Mensaje", ex.Message }
            });
            
            return this.BadRequest(MensajeErrorInterno, new List<string> { "VALIDACION_FALLIDA", HttpContext.TraceIdentifier });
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
    /// Endpoint de salud para verificar el estado del servicio de autenticación.
    /// </summary>
    /// <remarks>
    /// Este endpoint permite verificar el estado del microservicio de Autenticación.
    /// No requiere autenticación y puede ser usado por sistemas de monitoreo y health checks.
    /// </remarks>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Servicio operativo"
    /// - data: Objeto con:
    ///   - servicio (string): Nombre del servicio
    ///   - estado (string): Estado del servicio ("operativo")
    ///   - timestamp (DateTime): Fecha y hora UTC de la verificación
    /// - errors: null
    /// </returns>
    /// <response code="200">Servicio operativo. Retorna RespuestaApi con información del estado del servicio.</response>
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
    /// Procesa la devolución de llamada OAuth después de la autenticación con Microsoft.
    /// </summary>
    /// <remarks>
    /// Este endpoint recibe el código de autorización y el state de OAuth después de que el usuario
    /// se autentica con Microsoft. Intercambia el código por tokens de Microsoft, valida el state
    /// (protección CSRF), obtiene información del usuario y genera tokens JWT propios.
    /// 
    /// Flujo:
    /// 1. Se valida el state para prevenir ataques CSRF
    /// 2. Se intercambia el código de autorización por tokens de Microsoft
    /// 3. Se obtiene información del usuario desde Microsoft Graph
    /// 4. Se busca/valida el usuario en el sistema vía gRPC
    /// 5. Se genera una sesión OAuth y se almacena
    /// 6. Se generan tokens JWT propios (access y refresh)
    /// 7. Se retornan los tokens al cliente
    /// 
    /// Los tokens generados incluyen información del usuario (ID, correo, tipo, compañía) y tienen
    /// tiempos de expiración configurados.
    /// </remarks>
    /// <param name="solicitud">Solicitud de devolución de llamada OAuth (DevolucionLlamadaSolicitud). Debe incluir:
    /// - Code (string requerido): Código de autorización recibido de Microsoft OAuth
    /// - State (string requerido): Valor de state que se envió en la solicitud inicial (validación CSRF)
    /// </param>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Autenticación exitosa"
    /// - data: TokenRespuesta con:
    ///   - AccessToken (string): Token JWT de acceso para autenticación en APIs
    ///   - RefreshToken (string): Token JWT de refresco para obtener nuevos access tokens
    ///   - TokenType (string): Tipo de token (normalmente "Bearer")
    ///   - ExpiresIn (int): Tiempo de expiración del access token en segundos
    ///   - Usuario (UsuarioInfoRespuesta): Información del usuario autenticado con:
    ///     - IdUsuario (Guid): ID único del usuario
    ///     - Correo (string): Correo electrónico del usuario
    ///     - Nombre (string?): Nombre del usuario (opcional)
    ///     - Apellido (string?): Apellido del usuario (opcional)
    ///     - NombreCompleto (string?): Nombre completo del usuario (opcional)
    ///     - TipoUsuario (string): Tipo de usuario (ej: "Interno", "Externo")
    ///     - IdCompania (Guid?): ID de la compañía (IdTenant de CompaniaNegocio, opcional)
    ///     - IdAffinity (int?): ID Affinity de la compañía negocio (opcional)
    ///     - IdCodigoRol (Guid?): ID del código de rol de CompaniaNegocio (opcional)
    ///     - CodigoRol (string?): Código del rol de CompaniaNegocio (opcional, ej: "SPONSOR", "TPA", "BROKER")
    ///     - NombreCompania (string?): Nombre de la compañía (RazonSocial) (opcional)
    /// - errors: null
    /// </returns>
    /// <response code="200">Autenticación exitosa, retorna tokens. Retorna RespuestaApi con TokenRespuesta en la propiedad data, incluyendo access token, refresh token e información del usuario.</response>
    /// <response code="400">State inválido o código incorrecto. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 400
    /// - message: Mensaje descriptivo del error (ej: "State inválido", "Código de autorización inválido")
    /// - data: null
    /// - errors: Lista con códigos de error ["CALLBACK_FALLIDO", TraceId]
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error interno del servidor"
    /// - data: null
    /// - errors: Lista con códigos de error ["ERROR_INTERNO", TraceId]
    /// </response>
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
                    MensajeErrorInterno,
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
    /// Refresca un access token usando un refresh token válido.
    /// </summary>
    /// <remarks>
    /// Permite obtener un nuevo access token cuando el actual ha expirado, sin necesidad de
    /// reautenticarse. El refresh token debe ser válido y no haber expirado.
    /// 
    /// Flujo:
    /// 1. Se valida el refresh token (firma, expiración, revocación)
    /// 2. Se obtiene información del usuario desde el token
    /// 3. Se valida que el usuario siga activo en el sistema
    /// 4. Se genera un nuevo access token y un nuevo refresh token
    /// 5. Se invalida el refresh token anterior (rotación de tokens)
    /// 6. Se retornan los nuevos tokens al cliente
    /// 
    /// Los nuevos tokens tienen nuevos tiempos de expiración y el refresh token anterior
    /// queda invalidado para mayor seguridad.
    /// </remarks>
    /// <param name="solicitud">Solicitud de refresco de token (RefrescarTokenSolicitud). Debe incluir:
    /// - RefreshToken (string requerido): Token JWT de refresco válido y no expirado
    /// </param>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Token refrescado exitosamente"
    /// - data: TokenRespuesta con:
    ///   - AccessToken (string): Nuevo token JWT de acceso
    ///   - RefreshToken (string): Nuevo token JWT de refresco (el anterior queda invalidado)
    ///   - TokenType (string): Tipo de token (normalmente "Bearer")
    ///   - ExpiresIn (int): Tiempo de expiración del nuevo access token en segundos
    ///   - Usuario (UsuarioInfoRespuesta): Información del usuario autenticado con:
    ///     - IdUsuario (Guid): ID único del usuario
    ///     - Correo (string): Correo electrónico del usuario
    ///     - Nombre (string?): Nombre del usuario (opcional)
    ///     - Apellido (string?): Apellido del usuario (opcional)
    ///     - NombreCompleto (string?): Nombre completo del usuario (opcional)
    ///     - TipoUsuario (string): Tipo de usuario
    ///     - IdCompania (Guid?): ID de la compañía (IdTenant de CompaniaNegocio, opcional)
    ///     - IdAffinity (int?): ID Affinity de la compañía negocio (opcional)
    ///     - IdCodigoRol (Guid?): ID del código de rol de CompaniaNegocio (opcional)
    ///     - CodigoRol (string?): Código del rol de CompaniaNegocio (opcional, ej: "SPONSOR", "TPA", "BROKER")
    ///     - NombreCompania (string?): Nombre de la compañía (RazonSocial) (opcional)
    /// - errors: null
    /// </returns>
    /// <response code="200">Token refrescado exitosamente. Retorna RespuestaApi con TokenRespuesta en la propiedad data, incluyendo nuevos access token y refresh token. El refresh token anterior queda invalidado.</response>
    /// <response code="400">Refresh token inválido o expirado. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 400
    /// - message: Mensaje descriptivo del error (ej: "Refresh token inválido", "Refresh token expirado", "Refresh token revocado")
    /// - data: null
    /// - errors: Lista con códigos de error ["REFRESH_FALLIDO", TraceId]
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error interno del servidor"
    /// - data: null
    /// - errors: Lista con códigos de error ["ERROR_INTERNO", TraceId]
    /// </response>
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
    /// Cierra la sesión del usuario autenticado invalidando tokens y finalizando la sesión OAuth.
    /// </summary>
    /// <remarks>
    /// Este endpoint requiere autenticación JWT válida. Realiza las siguientes acciones:
    /// 1. Invalida el refresh token actual (marcándolo como revocado)
    /// 2. Finaliza la sesión OAuth asociada
    /// 3. Registra el evento de cierre de sesión para auditoría
    /// 
    /// Después de cerrar sesión:
    /// - El access token actual seguirá siendo válido hasta su expiración natural
    /// - El refresh token queda invalidado y no puede usarse para obtener nuevos tokens
    /// - El usuario deberá autenticarse nuevamente para obtener nuevos tokens
    /// 
    /// El usuario de auditoría y la información de sesión se obtienen del token JWT del header Authorization.
    /// </remarks>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Sesión cerrada exitosamente"
    /// - data: true (bool): Confirmación de que la sesión fue cerrada
    /// - errors: null
    /// </returns>
    /// <response code="200">Sesión cerrada exitosamente. Retorna RespuestaApi con true en la propiedad data. El refresh token queda invalidado y la sesión OAuth finalizada.</response>
    /// <response code="401">No autenticado. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 401
    /// - message: "Token inválido o no proporcionado"
    /// - data: null
    /// - errors: Lista con códigos de error ["NO_AUTORIZADO", TraceId]
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error interno del servidor"
    /// - data: null
    /// - errors: Lista con códigos de error ["ERROR_INTERNO", TraceId]
    /// </response>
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
