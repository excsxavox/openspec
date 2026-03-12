namespace SaludSa.IncentivoFunction.Infrastructure.Entidades;

/// <summary>
/// Entidad de sólo lectura que mapea las columnas necesarias de Ventas.Ventas.
/// No se usa para escritura; sólo para consultas LINQ con EF Core.
/// </summary>
/// <summary>
/// Entidad de sólo lectura que mapea columnas de Ventas.Ventas (alineada con Ventas.Core.Certificado.Entidades.Venta).
/// </summary>
internal class VentaLectura
{
    public Guid      IdVentas        { get; set; }
    public Guid      IdCompania      { get; set; }
    public Guid      IdVendedor      { get; set; }
    public DateTime? FechaVenta     { get; set; }
    public bool      Activo         { get; set; }
    public int       IdPlan         { get; set; }
    public int       IdGrupoProducto { get; set; }
    public int       IdProducto     { get; set; }
    public Guid      IdLugar        { get; set; }
}
