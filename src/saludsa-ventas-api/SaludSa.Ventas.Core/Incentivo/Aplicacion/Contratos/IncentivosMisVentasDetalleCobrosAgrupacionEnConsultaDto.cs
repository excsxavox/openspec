namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Opcional en el cuerpo de <c>POST .../incentivo-mis-ventas/consultar</c>: pide el detalle paginado de una celda de cobros por agrupación en la misma respuesta.
/// </summary>
public sealed class IncentivosMisVentasDetalleCobrosAgrupacionEnConsultaDto
{
    /// <summary>Código de la fila (<c>COBROS_AGRUP_…</c>).</summary>
    public string CodigoLinea { get; set; } = string.Empty;

    /// <summary>Clave de mes (<c>yyyy-MM</c>), igual que <c>columnasMes[].clave</c>.</summary>
    public string ClaveMes { get; set; } = string.Empty;

    /// <summary>Página del detalle (base 1). Por defecto 1 si no se envía o es inválida.</summary>
    public int PaginaDetalle { get; set; } = 1;

    /// <summary>Tamaño de página del detalle. Por defecto 10 si no se envía o es inválido.</summary>
    public int TamanoPaginaDetalle { get; set; } = 10;
}
