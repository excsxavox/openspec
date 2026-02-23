using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Dominio.Entidades;
using SaludSa.Perfil.Core.Dominio.ValueObjects;

namespace SaludSa.Perfil.Core.Aplicacion.Servicios;

/// <summary>
/// Servicio de mapeo para combinar datos de ComponenteMenuVO (gRPC) con PerfilComponenteUI (relación)
/// Encapsula la lógica de transformación de datos de múltiples fuentes
/// </summary>
public static class ServicioMapeoPerfilComponente
{
    /// <summary>
    /// Mapea un componente individual combinando datos del ComponenteMenuVO con la relación PerfilComponenteUI
    /// </summary>
    /// <param name="componente">Datos del componente obtenidos vía gRPC</param>
    /// <param name="relacion">Relación entre perfil y componente</param>
    /// <returns>DTO combinado con todos los datos</returns>
    public static PerfilComponenteUIDto Mapear(
        ComponenteMenuVO componente,
        PerfilComponenteUI relacion)
    {
        ArgumentNullException.ThrowIfNull(componente);
        ArgumentNullException.ThrowIfNull(relacion);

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
    public static List<PerfilComponenteUIDto> MapearLista(
        List<ComponenteMenuVO> componentes,
        List<PerfilComponenteUI> relaciones)
    {
        ArgumentNullException.ThrowIfNull(componentes);
        ArgumentNullException.ThrowIfNull(relaciones);

        // Crear diccionarios para lookup rápido
        var componentesDict = componentes.ToDictionary(c => c.Id);
        // Filtrar relaciones que tienen componente correspondiente y mapear
        var resultado = relaciones
            .Where(r => componentesDict.TryGetValue(r.IdComponenteUI, out var componente) && componente != null)
            .Select(r => Mapear(componentesDict[r.IdComponenteUI], r))
            .OrderBy(c => c.Orden)
            .ToList();

        return resultado;
    }
}

