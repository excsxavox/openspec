using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener usuarios por lugares
/// Retorna todos los usuarios que tengan alguno de los lugares especificados configurado
/// </summary>
public class ObtenerUsuariosPorLugaresCasoDeUso : IObtenerUsuariosPorLugaresCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del caso de uso para obtener usuarios por lugares
    /// </summary>
    /// <param name="usuarioRepositorio">Repositorio de usuarios</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public ObtenerUsuariosPorLugaresCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _loggerEventGrid = loggerEventGrid;
    }

    /// <summary>
    /// Ejecuta el caso de uso para obtener usuarios por lugares
    /// </summary>
    /// <param name="idUsuarioAutenticado">ID del usuario autenticado</param>
    /// <param name="solicitud">Solicitud con idCompania e idLugares</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de usuarios que tienen alguno de los lugares especificados</returns>
    public async Task<List<UsuarioJerarquiaRespuesta>> EjecutarAsync(
        Guid idUsuarioAutenticado,
        ObtenerUsuariosPorLugaresSolicitud solicitud,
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

            // Paso 4: Obtener usuarios que están en los lugares especificados
            var usuarios = await _usuarioRepositorio.ObtenerPorLugaresAsync(
                idCompania,
                solicitud.IdLugares,
                cancellationToken);

            // Paso 5: Mapear a DTOs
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
            _loggerEventGrid.Error("Error al obtener usuarios por lugares", ex);
            throw new InvalidOperationException("Error al obtener usuarios por lugares", ex);
        }
    }
}
