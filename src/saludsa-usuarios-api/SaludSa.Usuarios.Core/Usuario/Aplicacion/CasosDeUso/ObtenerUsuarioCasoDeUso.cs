using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un usuario por su ID
/// </summary>
public class ObtenerUsuarioCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly IServicioEncriptacion _servicioEncriptacion;
    private readonly ILogger<ObtenerUsuarioCasoDeUso> _logger;

    public ObtenerUsuarioCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        IServicioEncriptacion servicioEncriptacion,
        ILogger<ObtenerUsuarioCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _servicioEncriptacion = servicioEncriptacion;
        _logger = logger;
    }

    public async Task<UsuarioRespuesta> EjecutarAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Obteniendo usuario con ID: {IdUsuario}", idUsuario);

        var usuario = await _usuarioRepositorio.ObtenerPorIdAsync(idUsuario, cancellationToken);

        if (usuario == null)
        {
            throw new UsuarioNoEncontradoExcepcion(idUsuario);
        }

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
