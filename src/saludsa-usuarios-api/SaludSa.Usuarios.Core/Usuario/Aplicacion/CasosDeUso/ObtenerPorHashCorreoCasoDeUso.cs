using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un usuario por hash de correo (usado por Autenticación)
/// </summary>
public class ObtenerPorHashCorreoCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly IServicioEncriptacion _servicioEncriptacion;
    private readonly ILogger<ObtenerPorHashCorreoCasoDeUso> _logger;

    public ObtenerPorHashCorreoCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        IServicioEncriptacion servicioEncriptacion,
        ILogger<ObtenerPorHashCorreoCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _servicioEncriptacion = servicioEncriptacion;
        _logger = logger;
    }

    public async Task<UsuarioRespuesta> EjecutarAsync(
        ObtenerPorHashCorreoSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Buscando usuario por hash de correo");

        var usuario = await _usuarioRepositorio.ObtenerPorHashCorreoAsync(
            solicitud.HashCorreo, 
            cancellationToken);

        if (usuario == null)
        {
            _logger.LogWarning("Usuario no encontrado con hash: {HashCorreo}", solicitud.HashCorreo);
            throw new UsuarioNoEncontradoExcepcion("hash de correo proporcionado");
        }

        if (!usuario.EsActivo)
        {
            _logger.LogWarning("Usuario encontrado pero está inactivo: {IdUsuario}", usuario.IdUsuario);
            throw new ValidacionDominioExcepcion("El usuario no está activo");
        }

        _logger.LogInformation("Usuario encontrado: {IdUsuario}", usuario.IdUsuario);

        // Desencriptar correo para respuesta
        var correoDesencriptado = _servicioEncriptacion.Desencriptar(usuario.Correo);

        return new UsuarioRespuesta(
            usuario.IdUsuario,
            correoDesencriptado,
            usuario.HashCorreo,
            usuario.Nombre,
            usuario.Apellido,
            usuario.NombreCompleto,
            usuario.Tipo,
            usuario.Tipo.ToString(),
            usuario.IdEmpresa,
            usuario.EsActivo,
            usuario.FechaCreacion,
            usuario.FechaModificacion
        );
    }
}
