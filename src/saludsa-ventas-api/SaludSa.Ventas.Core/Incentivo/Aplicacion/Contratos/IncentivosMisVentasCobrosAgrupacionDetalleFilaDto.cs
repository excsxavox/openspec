namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Fila del modal «Detalle clientes ventas» para cobros por agrupación (identificación, titular, fecha de venta, agencia y producto).
/// </summary>
public sealed class IncentivosMisVentasCobrosAgrupacionDetalleFilaDto
{
    /// <summary>Número de identificación del titular (interviniente).</summary>
    public string Identificacion { get; set; } = string.Empty;

    /// <summary>Nombre del titular o razón social.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Fecha de venta (parte fecha); si no existe en BD, puede derivarse de creación.</summary>
    public DateTime? FechaVenta { get; set; }

    /// <summary>Texto de agencia / lugar de venta.</summary>
    public string Agencia { get; set; } = string.Empty;

    /// <summary>Nombre comercial del producto.</summary>
    public string Producto { get; set; } = string.Empty;
}
