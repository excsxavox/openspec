using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un usuario por correo (usado por Autenticación)
/// </summary>
public class ObtenerPorCorreoCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly ILogger<ObtenerPorCorreoCasoDeUso> _logger;

    public ObtenerPorCorreoCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        ILogger<ObtenerPorCorreoCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _logger = logger;
    }

    public async Task<UsuarioRespuesta> EjecutarAsync(
        ObtenerPorCorreoSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        var correo = solicitud.Correo.Trim();

        var usuario = await _usuarioRepositorio.ObtenerPorCorreoAsync(
            correo, 
            cancellationToken);

        if (usuario == null)
        {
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
                _logger.LogWarning("Usuario encontrado pero está inactivo: {IdUsuario}", idUsuario);
            }
            throw new ValidacionDominioExcepcion("El usuario no está activo");
        }

        return new UsuarioRespuesta(
            usuario.IdUsuario,
            usuario.Correo,
            usuario.HashCorreo,
            usuario.Nombre,
            usuario.Apellido,
            usuario.NombreCompleto,
            usuario.Documento,
            usuario.Tipo,
            usuario.Tipo.ToString(),
            usuario.IdCompania,
            IdPerfil: null, // No se obtiene perfil en este caso de uso (usado por autenticación)
            usuario.Activo,
            usuario.FechaCreacion,
            usuario.FechaModificacion,
            ZonaJerarquia: null, // No se construye jerarquía en este caso de uso (usado por autenticación)
            Lugares: new List<LugarJerarquiaDto>(), // No se construyen lugares en este caso de uso
            usuario.TipoIdentificacion,
            usuario.CodigoIdentificacion
        );
    }
}
