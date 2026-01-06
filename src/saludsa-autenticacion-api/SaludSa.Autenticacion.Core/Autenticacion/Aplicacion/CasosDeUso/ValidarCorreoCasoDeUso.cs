using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Contratos;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using Microsoft.Extensions.Logging;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso principal para validar correo y generar URL OAuth
/// Este es el endpoint REST principal que recibe la solicitud del cliente Angular
/// </summary>
public class ValidarCorreoCasoDeUso
{
    private readonly IValidadorCorreoServicio _validadorCorreo;
    private readonly IServicioHash _servicioHash;
    private readonly IServicioClienteUsuarios _servicioClienteUsuarios;
    private readonly IServicioEstadoOAuth _servicioEstadoOAuth;
    private readonly IConstruitorUrlOAuthServicio _construitorUrlOAuth;
    private readonly IProveedorConfiguracionOAuth _proveedorConfig;
    private readonly ILogger<ValidarCorreoCasoDeUso> _logger;

    public ValidarCorreoCasoDeUso(
        IValidadorCorreoServicio validadorCorreo,
        IServicioHash servicioHash,
        IServicioClienteUsuarios servicioClienteUsuarios,
        IServicioEstadoOAuth servicioEstadoOAuth,
        IConstruitorUrlOAuthServicio construitorUrlOAuth,
        IProveedorConfiguracionOAuth proveedorConfig,
        ILogger<ValidarCorreoCasoDeUso> logger)
    {
        _validadorCorreo = validadorCorreo;
        _servicioHash = servicioHash;
        _servicioClienteUsuarios = servicioClienteUsuarios;
        _servicioEstadoOAuth = servicioEstadoOAuth;
        _construitorUrlOAuth = construitorUrlOAuth;
        _proveedorConfig = proveedorConfig;
        _logger = logger;
    }

    public async Task<ValidarCorreoRespuesta> EjecutarAsync(
        ValidarCorreoSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Iniciando validación de correo: {Correo}", solicitud.Correo);
        }

        // PASO 1: Validar formato del correo
        if (!_validadorCorreo.ValidarFormato(solicitud.Correo))
        {
            var correo = solicitud.Correo;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Formato de correo inválido: {Correo}", correo);
            }
            throw new ValidacionDominioExcepcion("El formato del correo electrónico es inválido");
        }

        var correoLimpio = solicitud.Correo.Trim();
        var correoNormalizado = correoLimpio.ToLowerInvariant();

        // PASO 2: Calcular hash SHA-256 del correo
        var hashCorreo = _servicioHash.GenerarSha256(correoNormalizado);

        // PASO 3: Consultar usuario mediante gRPC a Usuarios.Service
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Consultando usuario en Usuarios.Service por correo");
        }
        var usuario = await _servicioClienteUsuarios.ObtenerPorCorreoAsync(correoLimpio, cancellationToken);

        if (usuario == null)
        {
            var correo = solicitud.Correo;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Usuario no encontrado con correo: {Correo}", correo);
            }
            throw new UsuarioNoEncontradoExcepcion(correo);
        }

        if (!usuario.Activo)
        {
            var idUsuario = usuario.IdUsuario;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Usuario inactivo intenta autenticarse: {IdUsuario}", idUsuario);
            }
            throw new ValidacionDominioExcepcion("El usuario no está activo en el sistema");
        }

        var tipoNumerico = usuario.TipoUsuario == "INTERNO" ? 1 : 2;
        if (_logger.IsEnabled(LogLevel.Information))
        {
            var idUsuario = usuario.IdUsuario;
            var tipo = usuario.TipoUsuario;
            _logger.LogInformation("Usuario encontrado: {IdUsuario}, Tipo: {Tipo}", idUsuario, tipo);
        }

        // PASO 4: Generar state, nonce y PKCE
        var (state, nonce, codeVerifier, codeChallenge) = _servicioEstadoOAuth.GenerarParametrosOAuth();

        // PASO 5: Obtener redirectUri según tipo de usuario
        var redirectUri = tipoNumerico == 1 
            ? (await _proveedorConfig.ObtenerConfiguracionInternaAsync()).RedirectUri
            : (await _proveedorConfig.ObtenerConfiguracionExternaAsync()).RedirectUri;

        // PASO 6: Crear y guardar sesión OAuth en Redis con PKCE
        var sesion = new SesionOAuth(
            state,
            nonce,
            hashCorreo,
            usuario.IdUsuario,
            tipoNumerico,
            usuario.IdCompania ?? Guid.Empty,
            redirectUri,
            ttlSegundos: 600, // 10 minutos
            codeVerifier);

        await _servicioEstadoOAuth.GuardarSesionAsync(sesion, cancellationToken);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Sesión OAuth con PKCE guardada en Redis con TTL de 600 segundos");
        }

        // PASO 7: Construir URL OAuth con PKCE según tipo de usuario
        var urlAutenticacion = _construitorUrlOAuth.ConstruirUrl(tipoNumerico, state, nonce, codeChallenge);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            var tipo = usuario.TipoUsuario;
            _logger.LogInformation("URL OAuth con PKCE construida para tipo de usuario: {Tipo}", tipo);
        }

        // PASO 8: Retornar respuesta
        return new ValidarCorreoRespuesta(
            UrlAutenticacion: urlAutenticacion,
            Tipo: usuario.TipoUsuario,
            Correo: solicitud.Correo,
            ExpiraEn: 600
        );
    }
}
