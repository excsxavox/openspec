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

    protected override async Task EjecutarAsync(CallbackContexto contexto, CancellationToken cancellationToken)
    {
        // Si hay errores previos o faltan datos, saltar este handler
        if (contexto.TieneErrores || 
            contexto.Usuario == null || 
            contexto.InfoUsuarioMicrosoft == null)
        {
            return;
        }

        _logger.LogInformation("Generando tokens JWT para usuario: {IdUsuario}", contexto.Usuario.IdUsuario);

        try
        {
            // 1. Generar access token
            var accessToken = _servicioGeneradorToken.GenerarAccessToken(
                contexto.Usuario.IdUsuario,
                contexto.Usuario.Correo,
                contexto.Usuario.TipoUsuario,
                contexto.Usuario.IdCompania,
                contexto.InfoUsuarioMicrosoft.NombreCompleto ?? contexto.Usuario.NombreCompleto);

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

            _logger.LogInformation("Tokens JWT generados y almacenados exitosamente para usuario: {IdUsuario}", 
                contexto.Usuario.IdUsuario);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al generar o guardar tokens");
            contexto.AgregarError("Error al generar tokens. Intente nuevamente.");
        }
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
