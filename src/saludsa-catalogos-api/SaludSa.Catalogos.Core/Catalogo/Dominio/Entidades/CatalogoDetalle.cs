namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

/// <summary>
/// Entidad de dominio para Catálogo Detalle
/// </summary>
public class CatalogoDetalle
{
    public Guid IdCatalogoDetalle { get; set; }
    public Guid IdCatalogoMaestro { get; set; }
    public Guid? IdEmpresa { get; set; } // Nullable para catálogos globales
    public int Nivel { get; set; }
    public string CodigoDetalle { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty;
    public int OrdenNivel { get; set; }
    public int OrdenRelacion { get; set; }
    public bool EstaActivo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime FechaActualizacion { get; set; }
    public DateTime FechaEliminacion { get; set; }

    // Navegación
    public virtual CatalogoMaestro? CatalogoMaestro { get; set; }
}

