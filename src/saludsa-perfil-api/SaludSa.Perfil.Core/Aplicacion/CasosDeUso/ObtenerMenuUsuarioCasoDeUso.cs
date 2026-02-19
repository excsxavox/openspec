using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Aplicacion.Puertos;
using SaludSa.Perfil.Core.Aplicacion.Servicios;
using SaludSa.Perfil.Core.Puertos;

namespace SaludSa.Perfil.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener el menú completo del usuario autenticado
/// </summary>
public class ObtenerMenuUsuarioCasoDeUso : IObtenerMenuUsuarioCasoDeUso
{
    private readonly IRepositorioUsuarioPerfil _repositorioPerfil;
    private readonly IServicioMenuExterno _servicioMenu;
    private readonly ServicioConstruccionMenu _constructorMenu;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="repositorioPerfil">Repositorio para obtener perfiles de usuario</param>
    /// <param name="servicioMenu">Servicio externo para obtener componentes de menú</param>
    /// <param name="constructorMenu">Servicio para construir el árbol de menú</param>
    /// <param name="loggerEventGrid">Logger para registro de excepciones</param>
    public ObtenerMenuUsuarioCasoDeUso(
        IRepositorioUsuarioPerfil repositorioPerfil,
        IServicioMenuExterno servicioMenu,
        ServicioConstruccionMenu constructorMenu,
        ILoggerPort loggerEventGrid)
    {
        _repositorioPerfil = repositorioPerfil ?? throw new ArgumentNullException(nameof(repositorioPerfil));
        _servicioMenu = servicioMenu ?? throw new ArgumentNullException(nameof(servicioMenu));
        _constructorMenu = constructorMenu ?? throw new ArgumentNullException(nameof(constructorMenu));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la obtención del menú completo del usuario basado en su perfil activo
    /// </summary>
    /// <param name="idUsuario">ID del usuario para obtener su menú</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Menú completo del usuario con estructura jerárquica</returns>
    /// <exception cref="EntidadNoEncontradaException">Si el usuario no tiene un perfil activo asignado</exception>
    public async Task<MenuUsuarioRespuesta> EjecutarAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        // 1. Obtener perfil activo del usuario con sus componentes asignados
        var usuarioPerfil = await _repositorioPerfil.ObtenerPerfilActivoPorUsuarioAsync(
            idUsuario,
            cancellationToken);

        if (usuarioPerfil == null)
        {
            throw new EntidadNoEncontradaException("PerfilUsuario", idUsuario);
        }

        // 2. Extraer IDs de componentes autorizados
        var idsComponentes = usuarioPerfil.Perfil.PerfilComponentesUI
            .Where(pc => pc.Activo)
            .Select(pc => pc.IdComponenteUI)
            .ToList();

        if (idsComponentes.Count == 0)
        {
            return new MenuUsuarioRespuesta(
                usuarioPerfil.Perfil.IdPerfil,
                usuarioPerfil.Perfil.CodigoPerfil,
                usuarioPerfil.Perfil.NombrePerfil,
                new List<MenuItemDto>()
            );
        }

        // 3. Obtener datos completos de los componentes desde el microservicio de Menu
        var componentes = await _servicioMenu.ObtenerComponentesPorIdsAsync(
            idsComponentes,
            cancellationToken);

        // 4. Construir arbol recursivo con los componentes
        var menu = _constructorMenu.ConstruirArbolRecursivo(
            componentes,
            usuarioPerfil.Perfil.PerfilComponentesUI.ToList());

        return new MenuUsuarioRespuesta(
            usuarioPerfil.Perfil.IdPerfil,
            usuarioPerfil.Perfil.CodigoPerfil,
            usuarioPerfil.Perfil.NombrePerfil,
            menu
        );
    }
}

