using Microsoft.Extensions.Logging;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Dominio.Entidades;
using SaludSa.Perfil.Core.Dominio.ValueObjects;

namespace SaludSa.Perfil.Core.Aplicacion.Servicios;

/// <summary>
/// Servicio de mapeo para combinar datos de ComponenteMenuVO (gRPC) con PerfilComponenteUI (relación)
/// Encapsula la lógica de transformación de datos de múltiples fuentes
/// </summary>
public class ServicioMapeoPerfilComponente
{
    private readonly ILogger<ServicioMapeoPerfilComponente> _logger;

    public ServicioMapeoPerfilComponente(ILogger<ServicioMapeoPerfilComponente> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Mapea un componente individual combinando datos del ComponenteMenuVO con la relación PerfilComponenteUI
    /// </summary>
    /// <param name="componente">Datos del componente obtenidos vía gRPC</param>
    /// <param name="relacion">Relación entre perfil y componente</param>
    /// <returns>DTO combinado con todos los datos</returns>
    public PerfilComponenteUIDto Mapear(
        ComponenteMenuVO componente,
        PerfilComponenteUI relacion)
    {
        if (componente == null)
            throw new ArgumentNullException(nameof(componente));
        if (relacion == null)
            throw new ArgumentNullException(nameof(relacion));

        return new PerfilComponenteUIDto(
            IdPerfilComponente: relacion.IdPerfilComponente,
            IdComponenteUI: componente.Id,
            CodigoComponente: componente.Codigo,
            NombreComponente: componente.Nombre,
            Ruta: componente.Ruta,
            Icono: componente.Icono,
            Orden: componente.Orden,
            EsVisibleComponente: componente.EsVisible,
            IdComponentePadre: componente.IdComponentePadre,
            EsVisiblePerfil: relacion.EsVisible,
            Activo: relacion.Activo
        );
    }

    /// <summary>
    /// Mapea una lista de componentes combinando datos de múltiples fuentes
    /// Solo incluye componentes que existen tanto en ComponenteMenuVO como en PerfilComponenteUI
    /// </summary>
    /// <param name="componentes">Lista de componentes obtenidos vía gRPC</param>
    /// <param name="relaciones">Lista de relaciones entre perfil y componentes</param>
    /// <returns>Lista de DTOs combinados, ordenados por Orden</returns>
    public List<PerfilComponenteUIDto> MapearLista(
        List<ComponenteMenuVO> componentes,
        List<PerfilComponenteUI> relaciones)
    {
        if (componentes == null)
            throw new ArgumentNullException(nameof(componentes));
        if (relaciones == null)
            throw new ArgumentNullException(nameof(relaciones));

        if (_logger.IsEnabled(LogLevel.Information))
        {
            var countComponentes = componentes.Count;
            var countRelaciones = relaciones.Count;
            _logger.LogInformation(
                "Mapeando {CountComponentes} componentes con {CountRelaciones} relaciones",
                countComponentes,
                countRelaciones);
        }

        // Crear diccionarios para lookup rápido
        var componentesDict = componentes.ToDictionary(c => c.Id);
        var relacionesDict = relaciones.ToDictionary(r => r.IdComponenteUI);

        // Filtrar relaciones que tienen componente correspondiente y mapear
        var resultado = relaciones
            .Where(r => componentesDict.ContainsKey(r.IdComponenteUI))
            .Select(r => Mapear(componentesDict[r.IdComponenteUI], r))
            .OrderBy(c => c.Orden)
            .ToList();

        if (_logger.IsEnabled(LogLevel.Information))
        {
            var count = resultado.Count;
            _logger.LogInformation("Mapeo completado: {Count} componentes mapeados", count);
        }

        // Log de componentes sin relación (para debugging)
        var componentesSinRelacion = componentes
            .Where(c => !relacionesDict.ContainsKey(c.Id))
            .ToList();
        if (componentesSinRelacion.Any())
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                var count = componentesSinRelacion.Count;
                _logger.LogWarning(
                    "Se encontraron {Count} componentes sin relación en el perfil",
                    count);
            }
        }

        return resultado;
    }
}

