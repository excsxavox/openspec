namespace SaludSa.IncentivoFunction.Infrastructure.Entidades;

/// <summary>
/// Fila del resultado de la primera agrupación (por año, mes, vendedor, plan, grupo, producto) con Ventas e IdLugares concatenados.
/// Se usa solo en memoria en VentasConsultaAdaptador (EF + LINQ).
/// </summary>
internal class VentaResumenGranularRow
{
    public int   Anio           { get; init; }
    public int   Mes            { get; init; }
    public Guid  IdVendedor     { get; init; }
    public int   IdPlan         { get; init; }
    public int   IdGrupoProducto { get; init; }
    public int   IdProducto     { get; init; }
    public int   Ventas         { get; init; }
    public string? IdLugaresAgg { get; init; }
}
