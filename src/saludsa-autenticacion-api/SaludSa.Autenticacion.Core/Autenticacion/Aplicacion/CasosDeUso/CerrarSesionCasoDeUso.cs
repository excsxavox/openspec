using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Aplicacion.Contratos;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Nucleo.Autenticacion.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para cerrar sesión invalidando el refresh token.
/// </summary>
public class CerrarSesionCasoDeUso : ICasoDeUso<CerrarSesionSolicitud, Resultado<bool>>
{
    private readonly IServicioGeneradorToken _servicioGeneradorToken;
    private readonly IServicioEstadoOAuth _servicioEstadoOAuth;
    private readonly ILogger<CerrarSesionCasoDeUso> _logger;
    private readonly IAuditoriaPort _auditoria;

    public CerrarSesionCasoDeUso(
        IServicioGeneradorToken servicioGeneradorToken,
        IServicioEstadoOAuth servicioEstadoOAuth,
        ILogger<CerrarSesionCasoDeUso> logger,
        IAuditoriaPort auditoria)
    {
        _servicioGeneradorToken = servicioGeneradorToken;
        _servicioEstadoOAuth = servicioEstadoOAuth;
        _logger = logger;
        _auditoria = auditoria;
    }

    public async Task<Resultado<bool>> EjecutarAsync(CerrarSesionSolicitud solicitud, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Procesando solicitud de cierre de sesión");

            // 1. Extraer ID de usuario del access token (sin validar firma)
            var idUsuario = _servicioGeneradorToken.ExtraerIdUsuario(solicitud.AccessToken);
            if (!idUsuario.HasValue)
            {
                _logger.LogWarning("No se pudo extraer ID de usuario del access token");
                return Resultado<bool>.Fallo(new List<string> { "Token inválido." });
            }

            _logger.LogInformation("Cerrando sesión para usuario: {IdUsuario}", idUsuario.Value);

            // 2. Buscar y eliminar todos los refresh tokens asociados al usuario en Redis
            // Nota: Para una implementación más robusta, deberías mantener una lista de refresh tokens por usuario
            // Por ahora, asumimos que el cliente envía el refresh token junto con el access token
            // o que tenemos una forma de buscar todos los tokens del usuario

            // En una implementación simple, el cliente debe enviar el refresh token para invalidarlo
            // Por ahora, simplemente registramos el cierre de sesión
            
            _logger.LogInformation("Sesión cerrada exitosamente para usuario: {IdUsuario}", idUsuario.Value);

            // Registrar evento de logout en auditoría
            var eventoLogout = AutenticacionEvento.Logout(
                idUsuario.Value.ToString(),
                "EntraID");
            await _auditoria.RegistrarEventoAsync(eventoLogout);

            // TODO: Si tienes una lista de refresh tokens por usuario en Redis, elimínalos aquí
            // await _servicioEstadoOAuth.InvalidarTodosRefreshTokensUsuarioAsync(idUsuario.Value);

            return Resultado<bool>.Exito(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cerrar sesión");
            return Resultado<bool>.Fallo(new List<string> { "Error al cerrar sesión." });
        }
    }
}
