namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para cambiar el estado de una venta (ej. a COMPLETADO) y opcionalmente actualizar IdCatTipoVenta.
/// </summary>
public record CambiarEstadoVentaRequest
{
    public Guid VentaId { get; init; }
    public string NuevoEstado { get; init; } = string.Empty;
    public int UsuarioId { get; init; }
    public string? Observacion { get; init; }
    public long? IdContratoAffinity { get; init; }
    /// <summary>
    /// GUID del detalle del catálogo CLASIFICACION_TIPO_VENTA. Se persiste en la columna IdCatTipoVenta de la venta.
    /// </summary>
    public string? IdCatTipoVenta { get; init; }
}
