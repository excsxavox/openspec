using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener usuarios por perfil y lugares
/// Retorna todos los usuarios que tengan el perfil especificado Y pertenezcan a alguno de los lugares especificados
/// </summary>
public class ObtenerUsuariosPorPerfilYLugaresCasoDeUso : IObtenerUsuariosPorPerfilYLugaresCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly IServicioPerfilUsuario _servicioPerfilUsuario;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del caso de uso para obtener usuarios por perfil y lugares
    /// </summary>
    /// <param name="usuarioRepositorio">Repositorio de usuarios</param>
    /// <param name="servicioPerfilUsuario">Servicio para obtener información de perfiles</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public ObtenerUsuariosPorPerfilYLugaresCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        IServicioPerfilUsuario servicioPerfilUsuario,
        ILoggerPort loggerEventGrid)
    {
        _usuarioRepositorio = usuarioRepositorio ?? throw new ArgumentNullException(nameof(usuarioRepositorio));
        _servicioPerfilUsuario = servicioPerfilUsuario ?? throw new ArgumentNullException(nameof(servicioPerfilUsuario));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta el caso de uso para obtener usuarios por perfil y lugares
    /// </summary>
    /// <param name="idUsuarioAutenticado">ID del usuario autenticado</param>
    /// <param name="solicitud">Solicitud con idCompania, idPerfil e idLugares</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de usuarios que tienen el perfil especificado y pertenecen a alguno de los lugares especificados</returns>
    public async Task<List<UsuarioJerarquiaRespuesta>> EjecutarAsync(
        Guid idUsuarioAutenticado,
        ObtenerUsuariosPorPerfilYLugaresSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Paso 1: Obtener el usuario autenticado para determinar idCompania si no viene en la solicitud
            var usuarioAutenticado = await _usuarioRepositorio.ObtenerPorIdAsync(idUsuarioAutenticado, cancellationToken);
            if (usuarioAutenticado == null)
            {
                throw new InvalidOperationException($"No se encontró el usuario autenticado con ID: {idUsuarioAutenticado}");
            }

            // Paso 2: Determinar idCompania (parámetro o del usuario autenticado)
            var idCompania = solicitud.IdCompania ?? usuarioAutenticado.IdCompania;

            // Paso 3: Validar que se proporcionaron lugares
            if (solicitud.IdLugares == null || solicitud.IdLugares.Count == 0)
            {
                return new List<UsuarioJerarquiaRespuesta>();
            }

            // Paso 4: Obtener IDs de usuarios que tienen el perfil especificado
            var idsUsuariosConPerfil = await _servicioPerfilUsuario.ObtenerUsuariosPorPerfilesAsync(
                new List<Guid> { solicitud.IdPerfil },
                idCompania,
                cancellationToken);

            if (idsUsuariosConPerfil == null || idsUsuariosConPerfil.Count == 0)
            {
                return new List<UsuarioJerarquiaRespuesta>();
            }

            // Paso 5: Obtener usuarios que tienen el perfil Y están en los lugares especificados
            var usuarios = await _usuarioRepositorio.ObtenerPorUsuariosYLugaresAsync(
                idCompania,
                idsUsuariosConPerfil,
                solicitud.IdLugares,
                cancellationToken);

            // Paso 6: Mapear a DTOs
            var resultado = usuarios.Select(u => new UsuarioJerarquiaRespuesta(
                IdUsuario: u.IdUsuario,
                IdAffinity: u.IdAffinity,
                Nombres: u.Nombre,
                Apellidos: u.Apellido
            )).ToList();

            return resultado;
        }
        catch (InvalidOperationException ex)
        {
            throw new InvalidOperationException(ex.Message, ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener usuarios por perfil y lugares", ex);
            throw new InvalidOperationException("Error al obtener usuarios por perfil y lugares", ex);
        }
    }
}
