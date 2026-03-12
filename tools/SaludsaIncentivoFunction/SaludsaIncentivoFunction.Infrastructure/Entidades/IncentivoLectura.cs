namespace SaludSa.IncentivoFunction.Infrastructure.Entidades;

/// <summary>
/// Entidad de sólo lectura que mapea las columnas de Incentivos.Incentivo para consultas con EF Core.
/// </summary>
internal class IncentivoLectura
{
    public int Id { get; set; }
    public int IdTipoIncentivo { get; set; }
    public int IdCompania { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
}
