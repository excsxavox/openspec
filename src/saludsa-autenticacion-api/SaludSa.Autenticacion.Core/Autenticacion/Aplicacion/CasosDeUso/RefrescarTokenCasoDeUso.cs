using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Aplicacion.Contratos;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Nucleo.Autenticacion.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para refrescar un access token usando un refresh token válido.
/// </summary>
public class RefrescarTokenCasoDeUso : ICasoDeUso<RefrescarTokenSolicitud, Resultado<TokenRespuesta>>
{
    private readonly IServicioEstadoOAuth _servicioEstadoOAuth;
    private readonly IServicioGeneradorToken _servicioGeneradorToken;
    private readonly IServicioClienteUsuarios _servicioClienteUsuarios;
    private readonly ILogger<RefrescarTokenCasoDeUso> _logger;
    private readonly IAuditoriaPort _auditoria;

    public RefrescarTokenCasoDeUso(
        IServicioEstadoOAuth servicioEstadoOAuth,
        IServicioGeneradorToken servicioGeneradorToken,
        IServicioClienteUsuarios servicioClienteUsuarios,
        ILogger<RefrescarTokenCasoDeUso> logger,
        IAuditoriaPort auditoria)
    {
        _servicioEstadoOAuth = servicioEstadoOAuth;
        _servicioGeneradorToken = servicioGeneradorToken;
        _servicioClienteUsuarios = servicioClienteUsuarios;
        _logger = logger;
        _auditoria = auditoria;
    }

    public async Task<Resultado<TokenRespuesta>> EjecutarAsync(RefrescarTokenSolicitud solicitud, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Procesando solicitud de refresco de token");

            // 1. Validar refresh token en Redis y obtener ID de usuario
            var idUsuario = await _servicioEstadoOAuth.ObtenerYEliminarRefreshTokenAsync(solicitud.RefreshToken);
            if (!idUsuario.HasValue)
            {
                _logger.LogWarning("Refresh token inválido o expirado");
                return Resultado<TokenRespuesta>.Fallo(new List<string> { "Refresh token inválido o expirado." });
            }

            _logger.LogInformation("Refresh token validado para usuario: {IdUsuario}", idUsuario.Value);

            // 2. Obtener usuario de la base de datos vía gRPC
            var usuario = await _servicioClienteUsuarios.ObtenerPorIdAsync(idUsuario.Value);
            if (usuario == null)
            {
                _logger.LogError("Usuario no encontrado para ID: {IdUsuario}", idUsuario.Value);
                return Resultado<TokenRespuesta>.Fallo(new List<string> { "Usuario no encontrado." });
            }

            if (!usuario.Activo)
            {
                _logger.LogWarning("Usuario inactivo intentó refrescar token: {IdUsuario}", usuario.IdUsuario);
                return Resultado<TokenRespuesta>.Fallo(new List<string> { "Usuario inactivo." });
            }

            _logger.LogInformation("Usuario encontrado y activo: {IdUsuario}", usuario.IdUsuario);

            // 3. Generar nuevo access token
            var nuevoAccessToken = _servicioGeneradorToken.GenerarAccessToken(
                usuario.IdUsuario,
                usuario.Correo,
                usuario.TipoUsuario,
                usuario.IdEmpresa,
                usuario.NombreCompleto
            );

            // 4. Generar nuevo refresh token
            var nuevoRefreshToken = _servicioGeneradorToken.GenerarRefreshToken();

            // 5. Guardar nuevo refresh token en Redis
            await _servicioEstadoOAuth.GuardarRefreshTokenAsync(
                nuevoRefreshToken,
                usuario.IdUsuario,
                TimeSpan.FromDays(30)
            );

            _logger.LogInformation("Nuevos tokens generados para usuario: {IdUsuario}", usuario.IdUsuario);

            // Registrar evento de token refrescado en auditoría
            var eventoRefresh = AutenticacionEvento.TokenRefrescado(
                usuario.Correo,
                "EntraID");
            await _auditoria.RegistrarEventoAsync(eventoRefresh);

            // 6. Construir respuesta
            var respuesta = new TokenRespuesta(
                AccessToken: nuevoAccessToken,
                RefreshToken: nuevoRefreshToken,
                TokenType: "Bearer",
                ExpiresIn: 3600,
                Usuario: new UsuarioInfoRespuesta(
                    usuario.IdUsuario,
                    usuario.Correo,
                    usuario.Nombre,
                    usuario.Apellido,
                    usuario.NombreCompleto,
                    usuario.TipoUsuario,
                    usuario.IdEmpresa
                )
            );

            return Resultado<TokenRespuesta>.Exito(respuesta);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al refrescar token");
            return Resultado<TokenRespuesta>.Fallo(new List<string> { "Error al refrescar token. Intente nuevamente." });
        }
    }
}
