using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un usuario por su IdAffinity (vendedor/asesor).
/// Se usa para resolver nombres de vendedores en reportes.
/// </summary>
public class ObtenerUsuarioPorIdAffinityCasoDeUso : IObtenerUsuarioPorIdAffinityCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del caso de uso.
    /// </summary>
    /// <param name="usuarioRepositorio">Repositorio de usuarios.</param>
    /// <param name="loggerEventGrid">Logger para registro de excepciones.</param>
    public ObtenerUsuarioPorIdAffinityCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _usuarioRepositorio = usuarioRepositorio ?? throw new ArgumentNullException(nameof(usuarioRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<Dominio.Entidades.Usuario?> EjecutarAsync(int idAffinity, CancellationToken cancellationToken = default)
    {
        if (idAffinity <= 0)
            return null;

        try
        {
            return await _usuarioRepositorio.ObtenerPorIdAffinityAsync(idAffinity, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener usuario por IdAffinity", ex);
            return null;
        }
    }
}
