namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Resultado del resumen de ventas agrupado por año, mes y vendedor.
/// </summary>
public class VentaResumenInfo
{
    public int  Anio        { get; init; }
    public int  Mes         { get; init; }
    public Guid IdVendedor  { get; init; }
    public int  TotalVentas { get; init; }
}
