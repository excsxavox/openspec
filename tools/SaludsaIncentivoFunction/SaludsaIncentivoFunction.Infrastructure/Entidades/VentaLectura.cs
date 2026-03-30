namespace SaludSa.IncentivoFunction.Infrastructure.Entidades;

/// <summary>
/// Entidad de sólo lectura que mapea columnas de Ventas.Ventas.
/// Incluye IdContratoAffinity para join con TEMP_HIS_CUB_PRIMER_CUOTA (ventas cobradas).
/// </summary>
internal class VentaLectura
{
    public Guid      IdVentas           { get; set; }
    public Guid      IdCompania         { get; set; }
    public Guid      IdVendedor         { get; set; }
    public DateTime? FechaVenta         { get; set; }
    public bool      Activo             { get; set; }
    public int       IdPlan             { get; set; }
    public int       IdGrupoProducto    { get; set; }
    public int       IdProducto         { get; set; }
    public Guid      IdLugar            { get; set; }

    /// <summary>
    /// ID del contrato en Affinity. Usado para join con TEMP_HIS_CUB_PRIMER_CUOTA (ID_CLIENTE_PLAN_PRODUCTO) y determinar ventas cobradas.
    /// </summary>
    public long? IdContratoAffinity { get; set; }

    /// <summary>
    /// Si no es nulo, la fila es un upgrade respecto a la venta padre (incentivos Internacional).
    /// </summary>
    public Guid? IdVentasPadre { get; set; }
}
