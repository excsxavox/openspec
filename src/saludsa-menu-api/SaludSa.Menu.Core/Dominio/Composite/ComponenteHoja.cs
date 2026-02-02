using SaludSa.Menu.Core.Aplicacion.DTOs;

namespace SaludSa.Menu.Core.Dominio.Composite;

/// <summary>
/// Representa un componente hoja (elemento final) del patrón Composite
/// Tiene una ruta y no puede contener hijos
/// </summary>
public class ComponenteHoja : IComponenteUI
{
    public Guid Id { get; }
    public string Codigo { get; }
    public string Nombre { get; }
    public string? Icono { get; }
    public string? Ruta { get; }
    public int Orden { get; }
    public bool EsVisible { get; }
    public bool EsHoja => true;

    /// <summary>
    /// Constructor del componente hoja
    /// </summary>
    /// <param name="id">ID del componente</param>
    /// <param name="codigo">Código del componente</param>
    /// <param name="nombre">Nombre del componente</param>
    /// <param name="icono">Icono del componente</param>
    /// <param name="ruta">Ruta del componente</param>
    /// <param name="orden">Orden de presentación</param>
    /// <param name="esVisible">Indica si el componente es visible</param>
    public ComponenteHoja(
        Guid id,
        string codigo,
        string nombre,
        string? icono,
        string? ruta,
        int orden,
        bool esVisible)
    {
        Id = id;
        Codigo = codigo;
        Nombre = nombre;
        Icono = icono;
        Ruta = ruta;
        Orden = orden;
        EsVisible = esVisible;
    }

    /// <summary>
    /// Obtiene los componentes hijos (una hoja no tiene hijos)
    /// </summary>
    /// <returns>Colección vacía</returns>
    public IEnumerable<IComponenteUI> ObtenerHijos()
    {
        // Una hoja no tiene hijos
        return Enumerable.Empty<IComponenteUI>();
    }

    /// <summary>
    /// Obtiene todos los componentes (solo retorna a sí mismo)
    /// </summary>
    /// <returns>Colección con solo este componente</returns>
    public IEnumerable<IComponenteUI> ObtenerTodosComponentes()
    {
        // Retorna solo a sí mismo
        return new[] { this };
    }

    /// <summary>
    /// Convierte el componente hoja a MenuItemDto
    /// </summary>
    /// <returns>DTO del menú sin hijos</returns>
    public MenuItemDto ToMenuItemDto()
    {
        return new MenuItemDto(
            Id: Id,
            Codigo: Codigo,
            Label: Nombre,
            Icon: Icono,
            Route: Ruta,
            Orden: Orden,
            EsVisible: EsVisible,
            Children: new List<MenuItemDto>() // Hoja no tiene hijos
        );
    }
}

