namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

/// <summary>
/// Entidad de dominio para Catálogo Maestro
/// </summary>
public class CatalogoMaestro
{
    public Guid IdCatalogoMaestro { get; set; }
    public Guid? IdEmpresa { get; set; } // Nullable para catálogos globales
    public string Codigo { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty;
    public int OrdenNivel { get; set; }
    public bool EstaActivo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime FechaActualizacion { get; set; }
    public DateTime FechaEliminacion { get; set; }

    // Navegación
    public virtual ICollection<CatalogoDetalle> Detalles { get; set; } = new List<CatalogoDetalle>();
}

