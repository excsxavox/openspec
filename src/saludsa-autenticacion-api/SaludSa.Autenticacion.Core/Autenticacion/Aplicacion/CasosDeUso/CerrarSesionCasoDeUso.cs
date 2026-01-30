using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para cerrar sesión invalidando tokens y registrando auditoría.
/// </summary>
public class CerrarSesionCasoDeUso : ICasoDeUso<ClaimsPrincipal, Resultado<bool>>
{
    private readonly ISesionRepositorio _sesionRepositorio;
    private readonly IRefreshTokenRepositorio _refreshTokenRepositorio;
    private readonly IUsuarioHistorialAccesoRepositorio _historialAccesoRepositorio;
    private readonly ILogger<CerrarSesionCasoDeUso> _logger;
    private readonly IAuditoriaPort _auditoria;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="sesionRepositorio">Repositorio para acceso a sesiones</param>
    /// <param name="refreshTokenRepositorio">Repositorio para acceso a refresh tokens</param>
    /// <param name="historialAccesoRepositorio">Repositorio para historial de accesos</param>
    /// <param name="logger">Logger para registro de eventos</param>
    /// <param name="auditoria">Servicio de auditoría</param>
    public CerrarSesionCasoDeUso(
        ISesionRepositorio sesionRepositorio,
        IRefreshTokenRepositorio refreshTokenRepositorio,
        IUsuarioHistorialAccesoRepositorio historialAccesoRepositorio,
        ILogger<CerrarSesionCasoDeUso> logger,
        IAuditoriaPort auditoria)
    {
        _sesionRepositorio = sesionRepositorio;
        _refreshTokenRepositorio = refreshTokenRepositorio;
        _historialAccesoRepositorio = historialAccesoRepositorio;
        _logger = logger;
        _auditoria = auditoria;
    }

    /// <summary>
    /// Ejecuta el cierre de sesión invalidando tokens y registrando auditoría
    /// </summary>
    /// <param name="usuario">Usuario autenticado desde los claims del token JWT</param>
    /// <param name="ipOrigen">IP de origen de la petición</param>
    /// <param name="userAgent">User-Agent del cliente</param>
    /// <param name="correlationId">ID de correlación para trazabilidad</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado indicando si el cierre de sesión fue exitoso</returns>
    public async Task<Resultado<bool>> EjecutarAsync(
        ClaimsPrincipal usuario,
        string ipOrigen,
        string userAgent,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Extraer ID de usuario desde los claims usando extension method
            var idUsuario = usuario.ObtenerIdUsuario();

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Cerrando sesión para usuario: {IdUsuario} desde IP: {IP}", idUsuario, ipOrigen);
            }

            // 2. Buscar sesión activa del usuario
            var sesionActiva = await _sesionRepositorio.ObtenerSesionActivaPorUsuarioAsync(idUsuario, cancellationToken);
            if (sesionActiva == null)
            {
                _logger.LogWarning("No se encontró sesión activa para el usuario: {IdUsuario}", idUsuario);
                
                // Registrar intento de logout sin sesión activa
                await _historialAccesoRepositorio.RegistrarEventoAsync(new UsuarioHistorialAcceso
                {
                    IdHistorialAcceso = Guid.NewGuid(),
                    IdUsuario = idUsuario,
                    TipoEvento = "LOGOUT_WITHOUT_ACTIVE_SESSION",
                    Descripcion = "Intento de logout sin sesión activa",
                    IpOrigen = ipOrigen,
                    UserAgent = userAgent,
                    UserAgentHash = ComputeSha256Hash(userAgent),
                    FechaEvento = DateTime.UtcNow,
                    ResultadoEvento = "EXITOSO",
                    NivelRiesgo = "BAJO",
                    DetallesAdicionales = JsonSerializer.Serialize(new { motivo = "sin_sesion_activa" }),
                    CorrelationId = correlationId,
                    CodigoRespuesta = 200
                }, cancellationToken);
                
                return Resultado<bool>.Exito(true); // No es un error, simplemente no hay sesión activa
            }

            // 3. Revocar todos los RefreshTokens de la sesión
            await _refreshTokenRepositorio.RevocarTokensDeSesionAsync(
                sesionActiva.IdSesion, 
                "LOGOUT", 
                cancellationToken);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var idSesion = sesionActiva.IdSesion;
                _logger.LogInformation("Tokens de sesión {IdSesion} revocados", idSesion);
            }

            // 4. Finalizar la sesión
            await _sesionRepositorio.FinalizarSesionAsync(
                sesionActiva.IdSesion, 
                "LOGOUT", 
                cancellationToken);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var idSesion = sesionActiva.IdSesion;
                _logger.LogInformation("Sesión {IdSesion} finalizada", idSesion);
            }

            // 5. Registrar evento de logout en auditoría
            await _historialAccesoRepositorio.RegistrarEventoAsync(new UsuarioHistorialAcceso
            {
                IdHistorialAcceso = Guid.NewGuid(),
                IdUsuario = idUsuario,
                TipoEvento = "LOGOUT_SUCCESS",
                Descripcion = "Cierre de sesión exitoso",
                IpOrigen = ipOrigen,
                UserAgent = userAgent,
                UserAgentHash = ComputeSha256Hash(userAgent),
                FechaEvento = DateTime.UtcNow,
                ResultadoEvento = "EXITOSO",
                NivelRiesgo = "BAJO",
                DetallesAdicionales = JsonSerializer.Serialize(new
                {
                    idSesion = sesionActiva.IdSesion.ToString(),
                    duracionSesion = (DateTime.UtcNow - sesionActiva.FechaInicio).TotalMinutes
                }),
                CorrelationId = correlationId,
                CodigoRespuesta = 200
            }, cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Sesión cerrada exitosamente para usuario: {IdUsuario}", idUsuario);
            }

            // Registrar evento de logout en EventGrid
            var eventoLogout = AutenticacionEvento.Logout(
                idUsuario.ToString(),
                "EntraID");
            await _auditoria.RegistrarEventoAsync(eventoLogout);

            return Resultado<bool>.Exito(true);
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Error de autenticación al cerrar sesión");
            return Resultado<bool>.Fallo(new List<string> { "Usuario no autenticado." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cerrar sesión");
            return Resultado<bool>.Fallo(new List<string> { "Error al cerrar sesión." });
        }
    }

    /// <summary>
    /// Método de la interfaz ICasoDeUso - llama a la sobrecarga con datos HTTP por defecto
    /// </summary>
    /// <param name="usuario">Usuario autenticado</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado del cierre de sesión</returns>
    public Task<Resultado<bool>> EjecutarAsync(
        ClaimsPrincipal usuario, 
        CancellationToken cancellationToken = default)
    {
        return EjecutarAsync(usuario, "unknown", "unknown", "unknown", cancellationToken);
    }

    /// <summary>
    /// Calcula el hash SHA-256 de un string
    /// </summary>
    /// <param name="input">String a hashear</param>
    /// <returns>Hash SHA-256 en formato hexadecimal en minúsculas</returns>
    private static string ComputeSha256Hash(string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
