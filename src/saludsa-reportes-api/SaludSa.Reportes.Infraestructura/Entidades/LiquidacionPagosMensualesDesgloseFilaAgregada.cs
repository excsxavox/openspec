namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Proyección intermedia tras agrupar filas de desglose de pagos mensuales (primer o segundo pago).
/// Permite reutilizar la misma agregación LINQ y mapear a los DTOs públicos correspondientes.
/// </summary>
internal sealed class LiquidacionPagosMensualesDesgloseFilaAgregada
{
    public short? IdEmpresa { get; set; }

    public int? IdProducto { get; set; }

    public short? IdGrupoProducto { get; set; }

    public int? IdPlanProducto { get; set; }

    public int? IdPlanDetalle { get; set; }

    public int? Mes { get; set; }

    public int? Anio { get; set; }

    public string? MesLetras { get; set; }

    public int Cantidad { get; set; }
}
