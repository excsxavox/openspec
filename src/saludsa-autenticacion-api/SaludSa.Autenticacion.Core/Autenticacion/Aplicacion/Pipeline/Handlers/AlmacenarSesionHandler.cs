using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;

/// <summary>
/// Handler que almacena la sesión del usuario en base de datos
/// y vincula el RefreshToken con la sesión creada
/// </summary>
public class AlmacenarSesionHandler : CallbackHandler
{
    private readonly ISesionRepositorio _sesionRepositorio;
    private readonly IRefreshTokenRepositorio _refreshTokenRepositorio;
    private readonly ILogger<AlmacenarSesionHandler> _logger;

    public AlmacenarSesionHandler(
        ISesionRepositorio sesionRepositorio,
        IRefreshTokenRepositorio refreshTokenRepositorio,
        ILogger<AlmacenarSesionHandler> logger)
    {
        _sesionRepositorio = sesionRepositorio;
        _refreshTokenRepositorio = refreshTokenRepositorio;
        _logger = logger;
    }

    protected override async Task EjecutarAsync(CallbackContexto contexto, CancellationToken cancellationToken)
    {
        // Si hay errores previos o faltan datos, saltar este handler
        if (contexto.TieneErrores || 
            contexto.Usuario == null ||
            contexto.IdRefreshToken == null)
        {
            return;
        }

        _logger.LogInformation("Almacenando sesión para usuario: {IdUsuario}", contexto.Usuario.IdUsuario);

        try
        {
            // 1. Calcular hash del UserAgent
            var userAgentHash = ComputeSha256Hash(contexto.UserAgent ?? "unknown");

            // 2. Crear la sesión
            var sesion = new Sesion
            {
                IdSesion = Guid.NewGuid(),
                IdUsuario = contexto.Usuario.IdUsuario,
                FechaInicio = DateTime.UtcNow,
                FechaUltimaActividad = DateTime.UtcNow,
                FechaExpiracion = DateTime.UtcNow.AddDays(30),
                IpOrigen = contexto.IpOrigen ?? "unknown",
                UserAgent = contexto.UserAgent ?? "unknown",
                UserAgentHash = userAgentHash,
                EstaActiva = true
            };

            // 3. Persistir en BD
            await _sesionRepositorio.CrearSesionAsync(sesion, cancellationToken);

            // 4. Vincular RefreshToken con la sesión
            await _refreshTokenRepositorio.VincularConSesionAsync(
                contexto.IdRefreshToken.Value,
                sesion.IdSesion,
                cancellationToken);

            // 5. Guardar IdSesion en el contexto para el siguiente handler
            contexto.IdSesion = sesion.IdSesion;

            _logger.LogInformation(
                "Sesión almacenada exitosamente: {IdSesion} para usuario: {IdUsuario}",
                sesion.IdSesion,
                contexto.Usuario.IdUsuario);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al almacenar sesión");
            contexto.AgregarError("Error al crear sesión. Intente nuevamente.");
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

