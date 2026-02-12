using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Aplicacion.Servicios;
using SaludSa.Perfil.Core.Puertos;

namespace SaludSa.Perfil.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener el menú completo del usuario autenticado
/// </summary>
public class ObtenerMenuUsuarioCasoDeUso
{
    private readonly IRepositorioUsuarioPerfil _repositorioPerfil;
    private readonly IServicioMenuExterno _servicioMenu;
    private readonly ServicioConstruccionMenu _constructorMenu;
    private readonly ILogger<ObtenerMenuUsuarioCasoDeUso> _logger;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="repositorioPerfil">Repositorio para obtener perfiles de usuario</param>
    /// <param name="servicioMenu">Servicio externo para obtener componentes de menú</param>
    /// <param name="constructorMenu">Servicio para construir el árbol de menú</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public ObtenerMenuUsuarioCasoDeUso(
        IRepositorioUsuarioPerfil repositorioPerfil,
        IServicioMenuExterno servicioMenu,
        ServicioConstruccionMenu constructorMenu,
        ILogger<ObtenerMenuUsuarioCasoDeUso> logger)
    {
        _repositorioPerfil = repositorioPerfil;
        _servicioMenu = servicioMenu;
        _constructorMenu = constructorMenu;
        _logger = logger;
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
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Obteniendo menú para usuario: {IdUsuario}", idUsuario);
        }

        // 1. Obtener perfil activo del usuario con sus componentes asignados
        var usuarioPerfil = await _repositorioPerfil.ObtenerPerfilActivoPorUsuarioAsync(
            idUsuario, 
            cancellationToken);

        if (usuarioPerfil == null)
        {
            throw new EntidadNoEncontradaException("PerfilUsuario", idUsuario);
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            var codigoPerfil = usuarioPerfil.Perfil.CodigoPerfil;
            var count = usuarioPerfil.Perfil.PerfilComponentesUI.Count;
            _logger.LogInformation(
                "Perfil encontrado: {CodigoPerfil} con {Count} componentes asignados",
                codigoPerfil,
                count);
        }

        // 2. Extraer IDs de componentes autorizados
        var idsComponentes = usuarioPerfil.Perfil.PerfilComponentesUI
            .Where(pc => pc.Activo)
            .Select(pc => pc.IdComponenteUI)
            .ToList();

        if (idsComponentes.Count == 0)
        {
            _logger.LogWarning("El perfil {CodigoPerfil} no tiene componentes asignados", 
                usuarioPerfil.Perfil.CodigoPerfil);

            return new MenuUsuarioRespuesta(
                usuarioPerfil.Perfil.IdPerfil,
                usuarioPerfil.Perfil.CodigoPerfil,
                usuarioPerfil.Perfil.NombrePerfil,
                new List<MenuItemDto>()
            );
        }

        // 3. Obtener datos completos de los componentes desde el microservicio de Menú
        var componentes = await _servicioMenu.ObtenerComponentesPorIdsAsync(
            idsComponentes, 
            cancellationToken);

        if (_logger.IsEnabled(LogLevel.Information))
        {
            var count = componentes.Count;
            _logger.LogInformation("Obtenidos {Count} componentes desde el servicio de menú", count);
        }

        // 4. Construir árbol recursivo con los componentes
        var menu = _constructorMenu.ConstruirArbolRecursivo(
            componentes, 
            usuarioPerfil.Perfil.PerfilComponentesUI.ToList());

        if (_logger.IsEnabled(LogLevel.Information))
        {
            var count = menu.Count;
            _logger.LogInformation("Menú construido con {Count} elementos raíz", count);
        }

        return new MenuUsuarioRespuesta(
            usuarioPerfil.Perfil.IdPerfil,
            usuarioPerfil.Perfil.CodigoPerfil,
            usuarioPerfil.Perfil.NombrePerfil,
            menu
        );
    }
}

