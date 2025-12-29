namespace SaludSa.Menu.Core.Dominio.Composite;

/// <summary>
/// Interfaz común del patrón Composite para componentes de UI
/// Permite tratar hojas y compuestos de manera uniforme
/// </summary>
public interface IComponenteUI
{
    /// <summary>
    /// Identificador único del componente
    /// </summary>
    Guid Id { get; }

    /// <summary>
    /// Código del componente
    /// </summary>
    string Codigo { get; }

    /// <summary>
    /// Nombre/Etiqueta del componente
    /// </summary>
    string Nombre { get; }

    /// <summary>
    /// Icono del componente
    /// </summary>
    string? Icono { get; }

    /// <summary>
    /// Ruta del componente (solo para hojas)
    /// </summary>
    string? Ruta { get; }

    /// <summary>
    /// Orden de presentación
    /// </summary>
    int Orden { get; }

    /// <summary>
    /// Indica si el componente es visible
    /// </summary>
    bool EsVisible { get; }

    /// <summary>
    /// Indica si es una hoja (elemento final) o un compuesto (contenedor)
    /// </summary>
    bool EsHoja { get; }

    /// <summary>
    /// Obtiene todos los componentes hijos (solo para compuestos)
    /// </summary>
    IEnumerable<IComponenteUI> ObtenerHijos();

    /// <summary>
    /// Obtiene todos los componentes de forma recursiva (árbol completo)
    /// </summary>
    IEnumerable<IComponenteUI> ObtenerTodosComponentes();

    /// <summary>
    /// Convierte el componente a MenuItemDto recursivo
    /// </summary>
    Aplicacion.DTOs.MenuItemDto ToMenuItemDto();
}

