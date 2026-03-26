using System.Collections.Generic;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Contratos;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Servicios;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Enums;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para refrescar un access token usando un refresh token válido.
/// </summary>
public class RefrescarTokenCasoDeUso : ICasoDeUso<RefrescarTokenSolicitud, Resultado<TokenRespuesta>>
{
    private readonly IServiciosRefrescoToken _serviciosRefrescoToken;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="serviciosRefrescoToken">Servicios necesarios para el refresco de tokens</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    /// <param name="auditoria">Servicio de auditoría</param>
    public RefrescarTokenCasoDeUso(
        IServiciosRefrescoToken serviciosRefrescoToken,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria)
    {
        _serviciosRefrescoToken = serviciosRefrescoToken;
        _loggerEventGrid = loggerEventGrid;
        _auditoria = auditoria;
    }

    /// <summary>
    /// Ejecuta el refresco de un access token usando un refresh token válido
    /// </summary>
    /// <param name="solicitud">Solicitud con el refresh token</param>
    /// <param name="ipOrigen">IP de origen de la petición</param>
    /// <param name="userAgent">User-Agent del cliente</param>
    /// <param name="correlationId">ID de correlación para trazabilidad</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado con nuevos tokens (access y refresh) o errores</returns>
    public async Task<Resultado<TokenRespuesta>> EjecutarAsync(
        RefrescarTokenSolicitud solicitud,
        string ipOrigen,
        string userAgent,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Calcular hash del RefreshToken recibido
            var tokenHash = ComputeSha256Hash(solicitud.RefreshToken);

            // 2. Buscar token en BD
            var tokenAntiguo = await _serviciosRefrescoToken.RepositorioTokenRefresco
                .ObtenerTokenActivoPorHashAsync(tokenHash, cancellationToken);
            if (tokenAntiguo == null || tokenAntiguo.EstaRevocado)
            {
                // Registrar intento fallido con nivel de riesgo ALTO
                await _serviciosRefrescoToken.RepositorioHistorialAccesoUsuario.RegistrarEventoAsync(new UsuarioHistorialAcceso
                {
                    IdHistorialAcceso = Guid.NewGuid(),
                    IdUsuario = tokenAntiguo?.IdUsuario,
                    TipoEvento = TipoEventoAuditoria.TokenRefreshFailed.ToStringValue(),
                    Descripcion = "Intento de usar token revocado o inválido",
                    IpOrigen = ipOrigen,
                    UserAgent = userAgent,
                    UserAgentHash = ComputeSha256Hash(userAgent),
                    FechaEvento = DateTime.UtcNow,
                    ResultadoEvento = ResultadoEventoAuditoria.Fallido.ToStringValue(),
                    NivelRiesgo = NivelRiesgoAuditoria.Alto.ToStringValue(),
                    DetallesAdicionales = JsonSerializer.Serialize(new { motivo = "token_revocado_o_invalido" }),
                    CorrelationId = correlationId,
                    CodigoRespuesta = (int)HttpStatusCode.BadRequest
                }, cancellationToken);
                
                return Resultado<TokenRespuesta>.Fallo(new List<string> { "Refresh token inválido o expirado." });
            }

            // 3. Validar en Redis
            var idUsuario = await _serviciosRefrescoToken.ServicioEstadoOAuth
                .ObtenerYEliminarRefreshTokenAsync(solicitud.RefreshToken, cancellationToken);
            if (!idUsuario.HasValue)
            {
                return Resultado<TokenRespuesta>.Fallo(new List<string> { "Refresh token inválido o expirado." });
            }

            // 4. Actualizar última actividad de sesión
            if (tokenAntiguo.IdSesion.HasValue)
            {
                await _serviciosRefrescoToken.RepositorioSesion
                    .ActualizarUltimaActividadAsync(tokenAntiguo.IdSesion.Value, cancellationToken);
            }

            // 5. Obtener usuario de la base de datos vía gRPC
            var usuario = await _serviciosRefrescoToken.ServicioClienteUsuarios.ObtenerPorIdAsync(
                idUsuario.Value,
                cancellationToken);
            if (usuario == null)
            {
                return Resultado<TokenRespuesta>.Fallo(new List<string> { "Usuario no encontrado." });
            }

            if (!usuario.Activo)
            {
                return Resultado<TokenRespuesta>.Fallo(new List<string> { "Usuario inactivo." });
            }

            // 6. Generar nuevo access token
            var nuevoAccessToken = _serviciosRefrescoToken.ServicioGeneradorToken.GenerarAccessToken(
                usuario.IdUsuario,
                usuario.Correo,
                usuario.TipoUsuario,
                usuario.IdCompania,
                usuario.NombreCompleto,
                idSesion: null,
                usuario.IdAffinity
            );

            // 7. Generar nuevo refresh token
            var nuevoRefreshToken = _serviciosRefrescoToken.ServicioGeneradorToken.GenerarRefreshToken();

            // 8. Obtener tiempo de expiración desde Key Vault (en minutos)
            var refreshTokenExpirationMinutes = await _serviciosRefrescoToken.ProveedorJwt.ObtenerRefreshTokenExpirationMinutesAsync();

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
            await _serviciosRefrescoToken.RepositorioTokenRefresco
                .GuardarRefreshTokenAsync(nuevoTokenEntidad, cancellationToken);

            // 10. Guardar nuevo refresh token en Redis
            await _serviciosRefrescoToken.ServicioEstadoOAuth.GuardarRefreshTokenAsync(
                nuevoRefreshToken,
                usuario.IdUsuario,
                TimeSpan.FromMinutes(refreshTokenExpirationMinutes),
                cancellationToken
            );

            // 11. Registrar evento exitoso en auditoría
            await _serviciosRefrescoToken.RepositorioHistorialAccesoUsuario.RegistrarEventoAsync(new UsuarioHistorialAcceso
            {
                IdHistorialAcceso = Guid.NewGuid(),
                IdUsuario = usuario.IdUsuario,
                TipoEvento = TipoEventoAuditoria.TokenRefreshSuccess.ToStringValue(),
                Descripcion = "Token refrescado exitosamente",
                IpOrigen = ipOrigen,
                UserAgent = userAgent,
                UserAgentHash = ComputeSha256Hash(userAgent),
                FechaEvento = DateTime.UtcNow,
                ResultadoEvento = ResultadoEventoAuditoria.Exitoso.ToStringValue(),
                NivelRiesgo = NivelRiesgoAuditoria.Bajo.ToStringValue(),
                DetallesAdicionales = JsonSerializer.Serialize(new
                {
                    idSesion = tokenAntiguo.IdSesion?.ToString(),
                    tokenPredecesor = tokenAntiguo.IdRefreshToken.ToString(),
                    nuevoTokenId = nuevoTokenEntidad.IdRefreshToken.ToString()
                }),
                CorrelationId = correlationId,
                CodigoRespuesta = 200
            }, cancellationToken);

            // Registrar evento de token refrescado en EventGrid
            var eventoRefresh = AutenticacionEvento.TokenRefrescado(
                usuario.Correo,
                ProveedorOAuth.EntraId.ToStringValue());
            await _auditoria.RegistrarEventoAsync(eventoRefresh);

            // 11. Obtener IdAffinity, IdCodigoRol, CodigoRol y NombreCompania de CompaniaNegocio
            int? idAffinity = null;
            Guid? idCodigoRol = null;
            string? codigoRol = null;
            string? nombreCompania = null;
            if (usuario.IdCompania.HasValue)
            {
                try
                {
                    var (idAffinityObtenido, encontrado, idCodigoRolObtenido, codigoRolObtenido, nombreCompaniaObtenido) = await _serviciosRefrescoToken.ServicioClienteUsuarios.ObtenerIdAffinityPorCompaniaAsync(
                        usuario.IdCompania.Value,
                        cancellationToken);
                    
                    if (encontrado)
                    {
                        idAffinity = idAffinityObtenido;
                        idCodigoRol = idCodigoRolObtenido;
                        codigoRol = codigoRolObtenido;
                        nombreCompania = nombreCompaniaObtenido;
                    }
                }
                catch (Exception ex)
                {
                    _loggerEventGrid.Warning(
                        "No se pudo obtener información de CompaniaNegocio",
                        new Dictionary<string, string>
                        {
                            { "IdCompania", usuario.IdCompania?.ToString() ?? "null" },
                            { "Error", ex.Message }
                        });
                    // Continuar sin información adicional si hay error
                }
            }

            // 12. Obtener tiempo de expiración del Access Token desde Key Vault (en segundos)
            var accessTokenExpirationMinutes = await _serviciosRefrescoToken.ProveedorJwt.ObtenerAccessTokenExpirationMinutesAsync();
            var expiresInSeconds = accessTokenExpirationMinutes * 60;

            // 13. Construir respuesta
            var respuesta = new TokenRespuesta(
                AccessToken: nuevoAccessToken,
                RefreshToken: nuevoRefreshToken,
                TokenType: TipoToken.Bearer.ToStringValue(),
                ExpiresIn: expiresInSeconds,
                Usuario: new UsuarioInfoRespuesta(
                    usuario.IdUsuario,
                    usuario.Correo,
                    usuario.Nombre,
                    usuario.Apellido,
                    usuario.NombreCompleto,
                    usuario.TipoUsuario,
                    usuario.IdCompania,
                    idAffinity,
                    idCodigoRol,
                    codigoRol,
                    nombreCompania
                )
            );

            return Resultado<TokenRespuesta>.Exito(respuesta);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al refrescar token", ex);
            return Resultado<TokenRespuesta>.Fallo(new List<string> { "Error al refrescar token. Intente nuevamente." });
        }
    }

    /// <summary>
    /// Método de la interfaz ICasoDeUso - llama a la sobrecarga con datos HTTP por defecto
    /// </summary>
    /// <param name="solicitud">Solicitud con el refresh token</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado del refresco de token</returns>
    public Task<Resultado<TokenRespuesta>> EjecutarAsync(
        RefrescarTokenSolicitud solicitud, 
        CancellationToken cancellationToken = default)
    {
        return EjecutarAsync(solicitud, "unknown", "unknown", "unknown", cancellationToken);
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
