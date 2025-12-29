using SaludSa.Menu.Core.Aplicacion.DTOs;

namespace SaludSa.Menu.Core.Dominio.Composite;

/// <summary>
/// Representa un componente compuesto (contenedor) del patrón Composite
/// No tiene ruta propia, pero puede contener otros componentes
/// </summary>
public class ComponenteCompuesto : IComponenteUI
{
    public Guid Id { get; }
    public string Codigo { get; }
    public string Nombre { get; }
    public string? Icono { get; }
    public string? Ruta => null; // Compuesto no tiene ruta propia
    public int Orden { get; }
    public bool EsVisible { get; }
    public bool EsHoja => false;

    private readonly List<IComponenteUI> _hijos;

    public ComponenteCompuesto(
        Guid id,
        string codigo,
        string nombre,
        string? icono,
        int orden,
        bool esVisible)
    {
        Id = id;
        Codigo = codigo;
        Nombre = nombre;
        Icono = icono;
        Orden = orden;
        EsVisible = esVisible;
        _hijos = new List<IComponenteUI>();
    }

    /// <summary>
    /// Agrega un componente hijo al compuesto
    /// </summary>
    public void AgregarHijo(IComponenteUI hijo)
    {
        if (hijo == null)
            throw new ArgumentNullException(nameof(hijo));

        _hijos.Add(hijo);
    }

    /// <summary>
    /// Agrega múltiples componentes hijos al compuesto
    /// </summary>
    public void AgregarHijos(IEnumerable<IComponenteUI> hijos)
    {
        if (hijos == null)
            throw new ArgumentNullException(nameof(hijos));

        foreach (var hijo in hijos)
        {
            AgregarHijo(hijo);
        }
    }

    public IEnumerable<IComponenteUI> ObtenerHijos()
    {
        return _hijos.OrderBy(h => h.Orden);
    }

    public IEnumerable<IComponenteUI> ObtenerTodosComponentes()
    {
        // Retorna a sí mismo y todos sus descendientes recursivamente
        yield return this;
        foreach (var hijo in ObtenerHijos())
        {
            foreach (var componente in hijo.ObtenerTodosComponentes())
            {
                yield return componente;
            }
        }
    }

    public MenuItemDto ToMenuItemDto()
    {
        // Construir hijos recursivamente
        var children = ObtenerHijos()
            .Select(hijo => hijo.ToMenuItemDto())
            .ToList();

        return new MenuItemDto(
            Id: Id,
            Codigo: Codigo,
            Label: Nombre,
            Icon: Icono,
            Route: null, // Compuesto no tiene ruta propia (aunque puede tener ruta en la entidad)
            Orden: Orden,
            EsVisible: EsVisible,
            Children: children
        );
    }
}

