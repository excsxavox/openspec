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

    public IEnumerable<IComponenteUI> ObtenerHijos()
    {
        // Una hoja no tiene hijos
        return Enumerable.Empty<IComponenteUI>();
    }

    public IEnumerable<IComponenteUI> ObtenerTodosComponentes()
    {
        // Retorna solo a sí mismo
        return new[] { this };
    }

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

