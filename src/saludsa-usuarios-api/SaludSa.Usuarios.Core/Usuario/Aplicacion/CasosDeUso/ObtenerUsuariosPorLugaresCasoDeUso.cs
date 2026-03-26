using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener usuarios por lugares
/// Retorna todos los usuarios que tengan alguno de los lugares especificados configurado
/// </summary>
public class ObtenerUsuariosPorLugaresCasoDeUso : IObtenerUsuariosPorLugaresCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly IServicioPerfilUsuario _servicioPerfilUsuario;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del caso de uso para obtener usuarios por lugares
    /// </summary>
    /// <param name="usuarioRepositorio">Repositorio de usuarios</param>
    /// <param name="servicioPerfilUsuario">Servicio para filtrar usuarios por perfil/componente UI</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public ObtenerUsuariosPorLugaresCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        IServicioPerfilUsuario servicioPerfilUsuario,
        ILoggerPort loggerEventGrid)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _servicioPerfilUsuario = servicioPerfilUsuario ?? throw new ArgumentNullException(nameof(servicioPerfilUsuario));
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

            // Paso 6: Si se especificó codigoComponenteUI, filtrar solo usuarios con perfil que tenga al menos uno de esos componentes
            if (!string.IsNullOrWhiteSpace(solicitud.CodigoComponenteUI))
            {
                var codigos = ParsearCodigosComponenteUI(solicitud.CodigoComponenteUI);
                var idsUsuariosConComponente = await ObtenerIdsUsuariosPorCodigosComponenteUIAsync(idCompania, codigos, cancellationToken);
                resultado = idsUsuariosConComponente.Count > 0
                    ? resultado.Where(r => idsUsuariosConComponente.Contains(r.IdUsuario)).ToList()
                    : new List<UsuarioJerarquiaRespuesta>();
            }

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

    /// <summary>
    /// Parsea la cadena de códigos de componente UI (ej: "GERENTE,COMISIONA") en una lista sin duplicados.
    /// </summary>
    /// <param name="codigoComponenteUI">Cadena con uno o más códigos separados por coma</param>
    /// <returns>Lista de códigos no vacíos y distintos</returns>
    private static List<string> ParsearCodigosComponenteUI(string? codigoComponenteUI)
    {
        if (string.IsNullOrWhiteSpace(codigoComponenteUI))
        {
            return new List<string>();
        }

        return codigoComponenteUI
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(c => c.Length > 0)
            .Distinct()
            .ToList();
    }

    /// <summary>
    /// Obtiene los IDs de usuarios que tienen un perfil con al menos uno de los componentes UI indicados.
    /// Ejecuta las consultas por código en paralelo y devuelve la unión de IDs.
    /// </summary>
    /// <param name="idCompania">ID de compañía</param>
    /// <param name="codigos">Lista de códigos de componente UI (ej: GERENTE, COMISIONA)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Conjunto de IDs de usuarios que tienen al menos uno de los componentes</returns>
    private async Task<HashSet<Guid>> ObtenerIdsUsuariosPorCodigosComponenteUIAsync(
        Guid idCompania,
        List<string> codigos,
        CancellationToken cancellationToken)
    {
        if (codigos.Count == 0)
        {
            return new HashSet<Guid>();
        }

        var tareas = codigos.Select(codigo =>
            _servicioPerfilUsuario.ObtenerUsuariosPorCodigoComponenteUIAsync(idCompania, codigo, cancellationToken));
        var listasIds = await Task.WhenAll(tareas);
        return listasIds.SelectMany(ids => ids).ToHashSet();
    }
}
