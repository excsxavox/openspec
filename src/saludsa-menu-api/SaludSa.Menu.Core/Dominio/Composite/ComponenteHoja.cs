using SaludSa.Menu.Core.Aplicacion.DTOs;

namespace SaludSa.Menu.Core.Dominio.Composite;

/// <summary>
/// Representa un componente hoja (elemento final) del patrón Composite
/// Tiene una ruta y no puede contener hijos
/// </summary>
public class ComponenteHoja : IComponenteUI
{
    /// <summary>
    /// Identificador unico del componente.
    /// </summary>
    public Guid Id { get; }

    /// <summary>
    /// Codigo funcional del componente.
    /// </summary>
    public string Codigo { get; }

    /// <summary>
    /// Nombre visible del componente.
    /// </summary>
    public string Nombre { get; }

    /// <summary>
    /// Icono asociado al componente.
    /// </summary>
    public string? Icono { get; }

    /// <summary>
    /// Ruta de navegacion asociada.
    /// </summary>
    public string? Ruta { get; }

    /// <summary>
    /// Orden de presentacion del componente.
    /// </summary>
    public int Orden { get; }

    /// <summary>
    /// Indica si el componente es visible.
    /// </summary>
    public bool EsVisible { get; }

    /// <summary>
    /// Indica que este componente es una hoja del arbol.
    /// </summary>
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

