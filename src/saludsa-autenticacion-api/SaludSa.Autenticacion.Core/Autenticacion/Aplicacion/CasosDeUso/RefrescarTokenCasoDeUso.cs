using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Contratos;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para refrescar un access token usando un refresh token válido.
/// </summary>
public class RefrescarTokenCasoDeUso : ICasoDeUso<RefrescarTokenSolicitud, Resultado<TokenRespuesta>>
{
    private readonly IServicioEstadoOAuth _servicioEstadoOAuth;
    private readonly IServicioGeneradorToken _servicioGeneradorToken;
    private readonly IServicioClienteUsuarios _servicioClienteUsuarios;
    private readonly IRefreshTokenRepositorio _refreshTokenRepositorio;
    private readonly ISesionRepositorio _sesionRepositorio;
    private readonly IUsuarioHistorialAccesoRepositorio _historialAccesoRepositorio;
    private readonly IConfiguration _configuration;
    private readonly ILogger<RefrescarTokenCasoDeUso> _logger;
    private readonly IAuditoriaPort _auditoria;

    public RefrescarTokenCasoDeUso(
        IServicioEstadoOAuth servicioEstadoOAuth,
        IServicioGeneradorToken servicioGeneradorToken,
        IServicioClienteUsuarios servicioClienteUsuarios,
        IRefreshTokenRepositorio refreshTokenRepositorio,
        ISesionRepositorio sesionRepositorio,
        IUsuarioHistorialAccesoRepositorio historialAccesoRepositorio,
        IConfiguration configuration,
        ILogger<RefrescarTokenCasoDeUso> logger,
        IAuditoriaPort auditoria)
    {
        _servicioEstadoOAuth = servicioEstadoOAuth;
        _servicioGeneradorToken = servicioGeneradorToken;
        _servicioClienteUsuarios = servicioClienteUsuarios;
        _refreshTokenRepositorio = refreshTokenRepositorio;
        _sesionRepositorio = sesionRepositorio;
        _historialAccesoRepositorio = historialAccesoRepositorio;
        _configuration = configuration;
        _logger = logger;
        _auditoria = auditoria;
    }

    public async Task<Resultado<TokenRespuesta>> EjecutarAsync(
        RefrescarTokenSolicitud solicitud,
        string ipOrigen,
        string userAgent,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Procesando solicitud de refresco de token desde IP: {IP}", ipOrigen);
            }

            // 1. Calcular hash del RefreshToken recibido
            var tokenHash = ComputeSha256Hash(solicitud.RefreshToken);

            // 2. Buscar token en BD
            var tokenAntiguo = await _refreshTokenRepositorio.ObtenerTokenActivoPorHashAsync(tokenHash, cancellationToken);
            if (tokenAntiguo == null || tokenAntiguo.EstaRevocado)
            {
                _logger.LogWarning("Intento de usar token revocado o inválido");
                
                // Registrar intento fallido con nivel de riesgo ALTO
                await _historialAccesoRepositorio.RegistrarEventoAsync(new UsuarioHistorialAcceso
                {
                    IdHistorialAcceso = Guid.NewGuid(),
                    IdUsuario = tokenAntiguo?.IdUsuario,
                    TipoEvento = "TOKEN_REFRESH_FAILED",
                    Descripcion = "Intento de usar token revocado o inválido",
                    IpOrigen = ipOrigen,
                    UserAgent = userAgent,
                    UserAgentHash = ComputeSha256Hash(userAgent),
                    FechaEvento = DateTime.UtcNow,
                    ResultadoEvento = "FALLIDO",
                    NivelRiesgo = "ALTO",
                    DetallesAdicionales = JsonSerializer.Serialize(new { motivo = "token_revocado_o_invalido" }),
                    CorrelationId = correlationId,
                    CodigoRespuesta = 400
                }, cancellationToken);
                
                return Resultado<TokenRespuesta>.Fallo(new List<string> { "Refresh token inválido o expirado." });
            }

            // 3. Validar en Redis
            var idUsuario = await _servicioEstadoOAuth.ObtenerYEliminarRefreshTokenAsync(solicitud.RefreshToken);
            if (!idUsuario.HasValue)
            {
                _logger.LogWarning("Refresh token no encontrado en Redis");
                return Resultado<TokenRespuesta>.Fallo(new List<string> { "Refresh token inválido o expirado." });
            }

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var idUsuarioVal = idUsuario.Value;
                _logger.LogInformation("Refresh token validado para usuario: {IdUsuario}", idUsuarioVal);
            }

            // 4. Actualizar última actividad de sesión
            if (tokenAntiguo.IdSesion.HasValue)
            {
                await _sesionRepositorio.ActualizarUltimaActividadAsync(tokenAntiguo.IdSesion.Value, cancellationToken);
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    var idSesion = tokenAntiguo.IdSesion.Value;
                    _logger.LogInformation("Sesión {IdSesion} actualizada", idSesion);
                }
            }

            // 5. Obtener usuario de la base de datos vía gRPC
            var usuario = await _servicioClienteUsuarios.ObtenerPorIdAsync(idUsuario.Value);
            if (usuario == null)
            {
                var idUsuarioVal = idUsuario.Value;
                if (_logger.IsEnabled(LogLevel.Error))
                {
                    _logger.LogError("Usuario no encontrado para ID: {IdUsuario}", idUsuarioVal);
                }
                return Resultado<TokenRespuesta>.Fallo(new List<string> { "Usuario no encontrado." });
            }

            if (!usuario.Activo)
            {
                var idUsuarioInactivo = usuario.IdUsuario;
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("Usuario inactivo intentó refrescar token: {IdUsuario}", idUsuarioInactivo);
                }
                return Resultado<TokenRespuesta>.Fallo(new List<string> { "Usuario inactivo." });
            }

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var idUsuarioEncontrado = usuario.IdUsuario;
                _logger.LogInformation("Usuario encontrado y activo: {IdUsuario}", idUsuarioEncontrado);
            }

            // 6. Generar nuevo access token
            var nuevoAccessToken = _servicioGeneradorToken.GenerarAccessToken(
                usuario.IdUsuario,
                usuario.Correo,
                usuario.TipoUsuario,
                usuario.IdCompania,
                usuario.NombreCompleto
            );

            // 7. Generar nuevo refresh token
            var nuevoRefreshToken = _servicioGeneradorToken.GenerarRefreshToken();

            // 8. Obtener tiempo de expiración desde configuración (en minutos)
            var refreshTokenExpirationMinutes = int.Parse(_configuration["Jwt:RefreshTokenExpirationMinutes"] ?? "2880"); // 2 días por defecto

            // 9. Guardar nuevo RefreshToken en BD con rotation
            var nuevoTokenHash = ComputeSha256Hash(nuevoRefreshToken);
            var nuevoTokenEntidad = new RefreshToken
            {
                IdRefreshToken = Guid.NewGuid(),
                IdUsuario = usuario.IdUsuario,
                IdSesion = tokenAntiguo.IdSesion,
                TokenHash = nuevoTokenHash,
                FechaEmision = DateTime.UtcNow,
                FechaExpiracion = DateTime.UtcNow.AddMinutes(refreshTokenExpirationMinutes),
                EstaRevocado = false,
                IdTokenPredecesor = tokenAntiguo.IdRefreshToken,
                IpOrigen = ipOrigen
            };
            await _refreshTokenRepositorio.GuardarRefreshTokenAsync(nuevoTokenEntidad, cancellationToken);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Nuevo RefreshToken guardado en BD con rotation");
            }

            // 10. Guardar nuevo refresh token en Redis
            await _servicioEstadoOAuth.GuardarRefreshTokenAsync(
                nuevoRefreshToken,
                usuario.IdUsuario,
                TimeSpan.FromMinutes(refreshTokenExpirationMinutes)
            );

            // 11. Registrar evento exitoso en auditoría
            await _historialAccesoRepositorio.RegistrarEventoAsync(new UsuarioHistorialAcceso
            {
                IdHistorialAcceso = Guid.NewGuid(),
                IdUsuario = usuario.IdUsuario,
                TipoEvento = "TOKEN_REFRESH_SUCCESS",
                Descripcion = "Token refrescado exitosamente",
                IpOrigen = ipOrigen,
                UserAgent = userAgent,
                UserAgentHash = ComputeSha256Hash(userAgent),
                FechaEvento = DateTime.UtcNow,
                ResultadoEvento = "EXITOSO",
                NivelRiesgo = "BAJO",
                DetallesAdicionales = JsonSerializer.Serialize(new
                {
                    idSesion = tokenAntiguo.IdSesion?.ToString(),
                    tokenPredecesor = tokenAntiguo.IdRefreshToken.ToString(),
                    nuevoTokenId = nuevoTokenEntidad.IdRefreshToken.ToString()
                }),
                CorrelationId = correlationId,
                CodigoRespuesta = 200
            }, cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var idUsuarioAuditado = usuario.IdUsuario;
                _logger.LogInformation("Nuevos tokens generados y auditados para usuario: {IdUsuario}", idUsuarioAuditado);
            }

            // Registrar evento de token refrescado en EventGrid
            var eventoRefresh = AutenticacionEvento.TokenRefrescado(
                usuario.Correo,
                "EntraID");
            await _auditoria.RegistrarEventoAsync(eventoRefresh);

            // 11. Construir respuesta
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
                    usuario.IdCompania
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

    /// <summary>
    /// Método de la interfaz ICasoDeUso - llama a la sobrecarga con datos HTTP por defecto
    /// </summary>
    public Task<Resultado<TokenRespuesta>> EjecutarAsync(
        RefrescarTokenSolicitud solicitud, 
        CancellationToken cancellationToken = default)
    {
        return EjecutarAsync(solicitud, "unknown", "unknown", "unknown", cancellationToken);
    }

    /// <summary>
    /// Calcula el hash SHA-256 de un string
    /// </summary>
    private static string ComputeSha256Hash(string input)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(input);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
