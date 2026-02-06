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
    private readonly IServicioClienteUsuarios _servicioClienteUsuarios;
    private readonly IServicioEstadoOAuth _servicioEstadoOAuth;
    private readonly IConstruitorUrlOAuthServicio _construitorUrlOAuth;
    private readonly IProveedorConfiguracionOAuth _proveedorConfig;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="validadorCorreo">Servicio para validar formato de correo</param>
    /// <param name="servicioClienteUsuarios">Servicio cliente gRPC para obtener usuarios</param>
    /// <param name="servicioEstadoOAuth">Servicio para gestionar estado OAuth en Redis</param>
    /// <param name="construitorUrlOAuth">Servicio para construir URLs de autenticación OAuth</param>
    /// <param name="proveedorConfig">Proveedor de configuración OAuth</param>
    public ValidarCorreoCasoDeUso(
        IValidadorCorreoServicio validadorCorreo,
        IServicioClienteUsuarios servicioClienteUsuarios,
        IServicioEstadoOAuth servicioEstadoOAuth,
        IConstruitorUrlOAuthServicio construitorUrlOAuth,
        IProveedorConfiguracionOAuth proveedorConfig)
    {
        _validadorCorreo = validadorCorreo;
        _servicioClienteUsuarios = servicioClienteUsuarios;
        _servicioEstadoOAuth = servicioEstadoOAuth;
        _construitorUrlOAuth = construitorUrlOAuth;
        _proveedorConfig = proveedorConfig;
    }

    /// <summary>
    /// Ejecuta la validación del correo y genera la URL de autenticación OAuth
    /// </summary>
    /// <param name="solicitud">Solicitud con el correo a validar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con URL de autenticación OAuth</returns>
    /// <exception cref="ValidacionDominioExcepcion">Si el formato del correo es inválido o el usuario no está activo</exception>
    /// <exception cref="UsuarioNoEncontradoExcepcion">Si el usuario no existe en el sistema</exception>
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

        var sesion = CrearSesionOAuth(usuario, tipoNumerico, state, nonce, redirectUri, codeVerifier, correoLimpio);
        await _servicioEstadoOAuth.GuardarSesionAsync(sesion, cancellationToken);

        var urlAutenticacion = _construitorUrlOAuth.ConstruirUrl(tipoNumerico, state, nonce, codeChallenge, correoLimpio);
        return CrearRespuesta(urlAutenticacion, usuario.TipoUsuario, solicitud.Correo);
    }

    /// <summary>
    /// Valida el formato del correo electrónico
    /// </summary>
    /// <param name="correo">Correo a validar</param>
    /// <exception cref="ValidacionDominioExcepcion">Si el formato del correo es inválido</exception>
    private void ValidarFormatoCorreo(string correo)
    {
        if (!_validadorCorreo.ValidarFormato(correo))
        {
            throw new ValidacionDominioExcepcion("El formato del correo electrónico es inválido");
        }
    }

    /// <summary>
    /// Obtiene un usuario activo por su correo electrónico
    /// </summary>
    /// <param name="correoLimpio">Correo electrónico limpio (sin espacios)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Usuario encontrado y activo</returns>
    /// <exception cref="UsuarioNoEncontradoExcepcion">Si el usuario no existe</exception>
    /// <exception cref="ValidacionDominioExcepcion">Si el usuario no está activo</exception>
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

    /// <summary>
    /// Convierte el tipo de usuario de string a número
    /// </summary>
    /// <param name="tipoUsuario">Tipo de usuario ("INTERNO" o "EXTERNO")</param>
    /// <returns>1 para INTERNO, 2 para EXTERNO</returns>
    private static int ObtenerTipoNumerico(string tipoUsuario)
        => tipoUsuario == "INTERNO" ? 1 : 2;

    /// <summary>
    /// Obtiene la URI de redirección según el tipo de usuario
    /// </summary>
    /// <param name="tipoNumerico">Tipo numérico del usuario (1=INTERNO, 2=EXTERNO)</param>
    /// <returns>URI de redirección para el callback OAuth</returns>
    private async Task<string> ObtenerRedirectUriAsync(int tipoNumerico)
    {
        return tipoNumerico == 1
            ? (await _proveedorConfig.ObtenerConfiguracionInternaAsync()).RedirectUri
            : (await _proveedorConfig.ObtenerConfiguracionExternaAsync()).RedirectUri;
    }

    /// <summary>
    /// Crea una nueva sesión OAuth con los datos proporcionados
    /// </summary>
    /// <param name="usuario">Usuario para el que se crea la sesión</param>
    /// <param name="tipoNumerico">Tipo numérico del usuario</param>
    /// <param name="state">State único para protección CSRF</param>
    /// <param name="nonce">Nonce para prevenir ataques de replay</param>
    /// <param name="redirectUri">URI de redirección para el callback</param>
    /// <param name="codeVerifier">Code verifier para PKCE</param>
    /// <param name="correo">Correo electrónico enviado en la solicitud inicial</param>
    /// <returns>Sesión OAuth creada</returns>
    private static SesionOAuth CrearSesionOAuth(
        UsuarioDto usuario,
        int tipoNumerico,
        string state,
        string nonce,
        string redirectUri,
        string codeVerifier,
        string correo)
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
            CodeVerifier = codeVerifier,
            Correo = correo
        });
    }

    /// <summary>
    /// Crea la respuesta de validación de correo
    /// </summary>
    /// <param name="urlAutenticacion">URL de autenticación OAuth generada</param>
    /// <param name="tipoUsuario">Tipo de usuario</param>
    /// <param name="correo">Correo electrónico validado</param>
    /// <returns>Respuesta con la URL de autenticación</returns>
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
