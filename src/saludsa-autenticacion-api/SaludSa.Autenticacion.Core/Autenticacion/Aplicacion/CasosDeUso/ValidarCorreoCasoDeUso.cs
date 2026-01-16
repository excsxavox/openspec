using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Contratos;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;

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

    public ValidarCorreoCasoDeUso(
        IValidadorCorreoServicio validadorCorreo,
        IServicioHash servicioHash,
        IServicioClienteUsuarios servicioClienteUsuarios,
        IServicioEstadoOAuth servicioEstadoOAuth,
        IConstruitorUrlOAuthServicio construitorUrlOAuth,
        IProveedorConfiguracionOAuth proveedorConfig)
    {
        _validadorCorreo = validadorCorreo;
        _servicioHash = servicioHash;
        _servicioClienteUsuarios = servicioClienteUsuarios;
        _servicioEstadoOAuth = servicioEstadoOAuth;
        _construitorUrlOAuth = construitorUrlOAuth;
        _proveedorConfig = proveedorConfig;
    }

    public async Task<ValidarCorreoRespuesta> EjecutarAsync(
        ValidarCorreoSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        ValidarFormatoCorreo(solicitud.Correo);

        var correoLimpio = solicitud.Correo.Trim();
        var usuario = await ObtenerUsuarioActivoAsync(correoLimpio, cancellationToken);
        var tipoNumerico = ObtenerTipoNumerico(usuario.TipoUsuario);

        var (state, nonce, codeVerifier, codeChallenge) = _servicioEstadoOAuth.GenerarParametrosOAuth();
        var redirectUri = await ObtenerRedirectUriAsync(tipoNumerico);

        var sesion = CrearSesionOAuth(usuario, tipoNumerico, state, nonce, redirectUri, codeVerifier);
        await _servicioEstadoOAuth.GuardarSesionAsync(sesion, cancellationToken);

        var urlAutenticacion = _construitorUrlOAuth.ConstruirUrl(tipoNumerico, state, nonce, codeChallenge);
        return CrearRespuesta(urlAutenticacion, usuario.TipoUsuario, solicitud.Correo);
    }

    private void ValidarFormatoCorreo(string correo)
    {
        if (!_validadorCorreo.ValidarFormato(correo))
        {
            throw new ValidacionDominioExcepcion("El formato del correo electrónico es inválido");
        }
    }

    private async Task<UsuarioDto> ObtenerUsuarioActivoAsync(
        string correoLimpio,
        CancellationToken cancellationToken)
    {
        var usuario = await _servicioClienteUsuarios.ObtenerPorCorreoAsync(correoLimpio, cancellationToken);
        if (usuario == null)
        {
            throw new UsuarioNoEncontradoExcepcion(correoLimpio);
        }

        if (!usuario.Activo)
        {
            throw new ValidacionDominioExcepcion("El usuario no está activo en el sistema");
        }

        return usuario;
    }

    private static int ObtenerTipoNumerico(string tipoUsuario)
        => tipoUsuario == "INTERNO" ? 1 : 2;

    private async Task<string> ObtenerRedirectUriAsync(int tipoNumerico)
    {
        return tipoNumerico == 1
            ? (await _proveedorConfig.ObtenerConfiguracionInternaAsync()).RedirectUri
            : (await _proveedorConfig.ObtenerConfiguracionExternaAsync()).RedirectUri;
    }

    private static SesionOAuth CrearSesionOAuth(
        UsuarioDto usuario,
        int tipoNumerico,
        string state,
        string nonce,
        string redirectUri,
        string codeVerifier)
    {
        return new SesionOAuth(new DatosSesionOAuth
        {
            State = state,
            Nonce = nonce,
            IdUsuario = usuario.IdUsuario,
            Tipo = tipoNumerico,
            IdCompania = usuario.IdCompania ?? Guid.Empty,
            RedirectUri = redirectUri,
            TtlSegundos = 600, // 10 minutos
            CodeVerifier = codeVerifier
        });
    }

    private static ValidarCorreoRespuesta CrearRespuesta(
        string urlAutenticacion,
        string tipoUsuario,
        string correo)
    {
        return new ValidarCorreoRespuesta(
            UrlAutenticacion: urlAutenticacion,
            Tipo: tipoUsuario,
            Correo: correo,
            ExpiraEn: 600);
    }
}
