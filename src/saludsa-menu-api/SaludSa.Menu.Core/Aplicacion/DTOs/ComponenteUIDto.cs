namespace SaludSa.Menu.Core.Aplicacion.DTOs;

/// <summary>
/// DTO para representar un componente de UI
/// </summary>
public class ComponenteUIDto
{
    /// <summary>
    /// Identificador unico del componente.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Codigo funcional del componente.
    /// </summary>
    public string Codigo { get; set; } = string.Empty;

    /// <summary>
    /// Nombre visible del componente.
    /// </summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>
    /// Icono asociado al componente.
    /// </summary>
    public string Icono { get; set; } = string.Empty;

    /// <summary>
    /// Ruta de navegacion asociada al componente.
    /// </summary>
    public string Ruta { get; set; } = string.Empty;

    /// <summary>
    /// Orden de presentacion en la interfaz.
    /// </summary>
    public int Orden { get; set; }

    /// <summary>
    /// Indica si el componente es visible para el usuario.
    /// </summary>
    public bool EsVisible { get; set; }

    /// <summary>
    /// Indica si el componente se encuentra activo.
    /// </summary>
    public bool Activo { get; set; }

    /// <summary>
    /// Identificador del componente padre, si aplica.
    /// </summary>
    public Guid? IdPadre { get; set; }
}

