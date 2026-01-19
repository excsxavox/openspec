namespace SaludSa.Menu.Core.Aplicacion.DTOs;

/// <summary>
/// DTO para representar un componente de UI
/// </summary>
public class ComponenteUIDto
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Icono { get; set; } = string.Empty;
    public string Ruta { get; set; } = string.Empty;
    public int Orden { get; set; }
    public bool EsVisible { get; set; }
    public bool Activo { get; set; }
    public Guid? IdPadre { get; set; }
}

