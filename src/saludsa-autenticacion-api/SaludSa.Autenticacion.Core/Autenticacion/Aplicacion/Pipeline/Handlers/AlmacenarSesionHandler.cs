using System.Security.Cryptography;
using System.Text;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;

/// <summary>
/// Handler que almacena la sesión del usuario en base de datos
/// y vincula el RefreshToken con la sesión creada
/// </summary>
public class AlmacenarSesionHandler : CallbackHandler
{
    private readonly ISesionRepositorio _sesionRepositorio;
    private readonly IRefreshTokenRepositorio _refreshTokenRepositorio;
    private readonly IServicioGeneradorToken _servicioGeneradorToken;
    private readonly IProveedorConfiguracionJwt _proveedorJwt;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Constructor del handler
    /// </summary>
    /// <param name="sesionRepositorio">Repositorio para acceso a sesiones</param>
    /// <param name="refreshTokenRepositorio">Repositorio para acceso a refresh tokens</param>
    /// <param name="servicioGeneradorToken">Servicio para generar tokens JWT</param>
    /// <param name="proveedorJwt">Proveedor de configuración JWT desde Key Vault</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public AlmacenarSesionHandler(
        ISesionRepositorio sesionRepositorio,
        IRefreshTokenRepositorio refreshTokenRepositorio,
        IServicioGeneradorToken servicioGeneradorToken,
        IProveedorConfiguracionJwt proveedorJwt,
        ILoggerPort logger)
    {
        _sesionRepositorio = sesionRepositorio;
        _refreshTokenRepositorio = refreshTokenRepositorio;
        _servicioGeneradorToken = servicioGeneradorToken;
        _proveedorJwt = proveedorJwt;
        _logger = logger;
    }

    /// <summary>
    /// Almacena la sesión del usuario en BD y vincula el RefreshToken con la sesión creada
    /// </summary>
    /// <param name="contexto">Contexto compartido del callback OAuth</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    protected override async Task EjecutarAsync(CallbackContexto contexto, CancellationToken cancellationToken)
    {
        // Si hay errores previos o faltan datos, saltar este handler
        if (contexto.TieneErrores || 
            contexto.Usuario == null ||
            contexto.IdRefreshToken == null)
        {
            return;
        }

        try
        {
            // 1. Calcular hash del UserAgent
            var userAgentHash = ComputeSha256Hash(contexto.UserAgent ?? "unknown");

            // 2. Obtener tiempo de expiración desde Key Vault (en minutos)
            var sessionExpirationMinutes = await _proveedorJwt.ObtenerSessionExpirationMinutesAsync();

            // 3. Crear la sesión
            var sesion = new Sesion
            {
                IdSesion = Guid.NewGuid(),
                IdUsuario = contexto.Usuario.IdUsuario,
                FechaInicio = DateTime.UtcNow,
                FechaUltimaActividad = DateTime.UtcNow,
                FechaExpiracion = DateTime.UtcNow.AddMinutes(sessionExpirationMinutes),
                IpOrigen = contexto.IpOrigen ?? "unknown",
                UserAgent = contexto.UserAgent ?? "unknown",
                UserAgentHash = userAgentHash,
                EstaActiva = true
            };

            // 4. Persistir en BD
            await _sesionRepositorio.CrearSesionAsync(sesion, cancellationToken);

            // 4. Vincular RefreshToken con la sesión
            await _refreshTokenRepositorio.VincularConSesionAsync(
                contexto.IdRefreshToken.Value,
                sesion.IdSesion,
                cancellationToken);

            // 5. Guardar IdSesion en el contexto
            contexto.IdSesion = sesion.IdSesion;

            // 6. REGENERAR AccessToken CON id_sesion
            var nuevoAccessToken = _servicioGeneradorToken.GenerarAccessToken(
                contexto.Usuario.IdUsuario,
                contexto.Usuario.Correo,
                contexto.Usuario.TipoUsuario,
                contexto.Usuario.IdCompania,
                contexto.InfoUsuarioMicrosoft?.NombreCompleto ?? contexto.Usuario.NombreCompleto,
                sesion.IdSesion, // NUEVO: Agregar IdSesion al token
                contexto.Usuario.IdAffinity); // NUEVO: Agregar IdAffinity al token

            contexto.AccessToken = nuevoAccessToken; // Reemplazar el token anterior
        }
        catch (Exception ex)
        {
            _logger.Error("Error al almacenar sesión", ex);
            contexto.AgregarError("Error al crear sesión. Intente nuevamente.");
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

