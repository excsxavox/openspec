using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;

/// <summary>
/// Handler que genera los tokens JWT internos (access y refresh)
/// y los guarda en Redis y BD
/// </summary>
public class GenerarTokenHandler : CallbackHandler
{
    private readonly IServicioGeneradorToken _servicioGeneradorToken;
    private readonly IServicioEstadoOAuth _servicioEstadoOAuth;
    private readonly IRefreshTokenRepositorio _refreshTokenRepositorio;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GenerarTokenHandler> _logger;

    /// <summary>
    /// Constructor del handler
    /// </summary>
    /// <param name="servicioGeneradorToken">Servicio para generar tokens JWT</param>
    /// <param name="servicioEstadoOAuth">Servicio para gestionar estado OAuth en Redis</param>
    /// <param name="refreshTokenRepositorio">Repositorio para guardar refresh tokens</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public GenerarTokenHandler(
        IServicioGeneradorToken servicioGeneradorToken,
        IServicioEstadoOAuth servicioEstadoOAuth,
        IRefreshTokenRepositorio refreshTokenRepositorio,
        IConfiguration configuration,
        ILogger<GenerarTokenHandler> logger)
    {
        _servicioGeneradorToken = servicioGeneradorToken;
        _servicioEstadoOAuth = servicioEstadoOAuth;
        _refreshTokenRepositorio = refreshTokenRepositorio;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Genera los tokens JWT (access y refresh) y los guarda en Redis y BD
    /// </summary>
    /// <param name="contexto">Contexto compartido del callback OAuth</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    protected override async Task EjecutarAsync(CallbackContexto contexto, CancellationToken cancellationToken)
    {
        // Si hay errores previos o faltan datos, saltar este handler
        if (contexto.TieneErrores || 
            contexto.Usuario == null || 
            contexto.InfoUsuarioMicrosoft == null)
        {
            return;
        }

        try
        {
            // 1. Generar access token
            var accessToken = _servicioGeneradorToken.GenerarAccessToken(
                contexto.Usuario.IdUsuario,
                contexto.Usuario.Correo,
                contexto.Usuario.TipoUsuario,
                contexto.Usuario.IdCompania,
                contexto.InfoUsuarioMicrosoft.NombreCompleto ?? contexto.Usuario.NombreCompleto,
                idSesion: null,
                contexto.Usuario.IdAffinity);

            contexto.AccessToken = accessToken;

            // 2. Generar refresh token
            var refreshToken = _servicioGeneradorToken.GenerarRefreshToken();
            contexto.RefreshToken = refreshToken;

            // 3. Obtener tiempo de expiración desde configuración (en minutos)
            var refreshTokenExpirationMinutes = int.Parse(_configuration["Jwt:RefreshTokenExpirationMinutes"] ?? "2880"); // 2 días por defecto

            // 4. Guardar refresh token en Redis (validación rápida)
            await _servicioEstadoOAuth.GuardarRefreshTokenAsync(
                refreshToken,
                contexto.Usuario.IdUsuario,
                TimeSpan.FromMinutes(refreshTokenExpirationMinutes),
                cancellationToken);

            // 5. NUEVO: Guardar refresh token en BD (auditoría permanente)
            var tokenHash = ComputeSha256Hash(refreshToken);
            var refreshTokenEntidad = new RefreshToken
            {
                IdRefreshToken = Guid.NewGuid(),
                IdUsuario = contexto.Usuario.IdUsuario,
                IdSesion = null, // Se vinculará en el siguiente handler
                TokenHash = tokenHash,
                FechaEmision = DateTime.UtcNow,
                FechaExpiracion = DateTime.UtcNow.AddMinutes(refreshTokenExpirationMinutes),
                EstaRevocado = false,
                IpOrigen = contexto.IpOrigen ?? "unknown"
            };

            await _refreshTokenRepositorio.GuardarRefreshTokenAsync(refreshTokenEntidad, cancellationToken);

            // Guardar ID para que el siguiente handler pueda vincularlo a la sesión
            contexto.IdRefreshToken = refreshTokenEntidad.IdRefreshToken;
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al generar o guardar tokens: {Mensaje}", mensaje);
            }
            contexto.AgregarError("Error al generar tokens. Intente nuevamente.");
        }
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
