using SaludSa.Menu.Core.Aplicacion.DTOs;

namespace SaludSa.Menu.Core.Dominio.Composite;

/// <summary>
/// Representa un componente compuesto (contenedor) del patrón Composite
/// No tiene ruta propia, pero puede contener otros componentes
/// </summary>
public class ComponenteCompuesto : IComponenteUI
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
    /// Ruta de navegacion del componente compuesto.
    /// </summary>
    public string? Ruta => null; // Compuesto no tiene ruta propia

    /// <summary>
    /// Orden de presentacion del componente.
    /// </summary>
    public int Orden { get; }

    /// <summary>
    /// Indica si el componente es visible.
    /// </summary>
    public bool EsVisible { get; }

    /// <summary>
    /// Indica que este componente no es una hoja.
    /// </summary>
    public bool EsHoja => false;

    private readonly List<IComponenteUI> _hijos;

    /// <summary>
    /// Constructor del componente compuesto
    /// </summary>
    /// <param name="id">ID del componente</param>
    /// <param name="codigo">Código del componente</param>
    /// <param name="nombre">Nombre del componente</param>
    /// <param name="icono">Icono del componente</param>
    /// <param name="orden">Orden de presentación</param>
    /// <param name="esVisible">Indica si el componente es visible</param>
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
    /// <param name="hijo">Componente hijo a agregar</param>
    /// <exception cref="ArgumentNullException">Si el hijo es null</exception>
    public void AgregarHijo(IComponenteUI hijo)
    {
        ArgumentNullException.ThrowIfNull(hijo);
        _hijos.Add(hijo);
    }

    /// <summary>
    /// Agrega múltiples componentes hijos al compuesto
    /// </summary>
    /// <param name="hijos">Colección de componentes hijos a agregar</param>
    /// <exception cref="ArgumentNullException">Si la colección de hijos es null</exception>
    public void AgregarHijos(IEnumerable<IComponenteUI> hijos)
    {
        ArgumentNullException.ThrowIfNull(hijos);

        foreach (var hijo in hijos)
        {
            AgregarHijo(hijo);
        }
    }

    /// <summary>
    /// Obtiene todos los componentes hijos ordenados por orden
    /// </summary>
    /// <returns>Colección de componentes hijos ordenados</returns>
    public IEnumerable<IComponenteUI> ObtenerHijos()
    {
        return _hijos.OrderBy(h => h.Orden);
    }

    /// <summary>
    /// Obtiene todos los componentes de forma recursiva (árbol completo)
    /// </summary>
    /// <returns>Colección de todos los componentes incluyendo a sí mismo y descendientes</returns>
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

    /// <summary>
    /// Convierte el componente compuesto a MenuItemDto recursivo
    /// </summary>
    /// <returns>DTO del menú con hijos incluidos</returns>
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

