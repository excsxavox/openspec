namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Fila de venta con primera cuota CUB para respuestas HTTP/gRPC (mapeo desde <c>VentaConPrimeraCuotaCubPorRangoLectura</c>).
/// </summary>
public class VentaConPrimeraCuotaCubPeriodoFilaRespuestaDto
{
    /// <summary>Identificador de la venta.</summary>
    public Guid IdVentas { get; set; }

    /// <summary>Compañía de la venta.</summary>
    public Guid IdCompania { get; set; }

    /// <summary>Lugar (agencia) de la venta.</summary>
    public Guid IdLugar { get; set; }

    /// <summary>Contrato Affinity enlazado a CUB.</summary>
    public long IdContratoAffinity { get; set; }

    /// <summary>Fecha de venta usada en el filtro de rango.</summary>
    public DateTime? FechaVenta { get; set; }

    /// <summary>Plan de la venta.</summary>
    public int IdPlan { get; set; }

    /// <summary>Producto de la venta (<c>Ventas.IdProducto</c>).</summary>
    public int IdProducto { get; set; }

    /// <summary>Grupo de producto de la venta (<c>Ventas.IdGrupoProducto</c>).</summary>
    public int IdGrupoProducto { get; set; }

    /// <summary>Vendedor de la venta.</summary>
    public Guid IdVendedor { get; set; }

    /// <summary>Estado catálogo de la venta.</summary>
    public string IdCatEstado { get; set; } = string.Empty;

    /// <summary>Venta origen si aplica upgrade; null si es venta nueva.</summary>
    public Guid? IdVentasPadre { get; set; }

    /// <summary>Clave en historial CUB (cliente plan producto).</summary>
    public int IdClientePlanProducto { get; set; }

    /// <summary>Fecha pagada registrada en CUB.</summary>
    public DateTime? CmpFechaPagada { get; set; }

    /// <summary>Estado de pago en CUB si existe.</summary>
    public int? IdEstadoDePago { get; set; }
}
