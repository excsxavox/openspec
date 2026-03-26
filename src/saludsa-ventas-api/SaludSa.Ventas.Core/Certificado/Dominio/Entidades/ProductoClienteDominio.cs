namespace SaludSa.Ventas.Core.Certificado.Dominio.Entidades;

/// <summary>
/// Entidad de dominio que representa un producto del cliente
/// </summary>
public sealed class ProductoClienteDominio
{
    public Guid IdVenta { get; init; }
    public int IdPlan { get; init; }
    public Guid IdCompania { get; init; }
    public decimal Monto { get; init; }
    public string IdCatPeriodicidadPago { get; init; } = string.Empty;
    public string IdCatEstado { get; init; } = string.Empty;
    public bool Activo { get; init; }
    public DateTime? FechaCreacion { get; init; }
    public DateTime? FechaVenta { get; init; }
    /// <summary>
    /// Fecha de fin de cobertura almacenada en la venta (cuando existe).
    /// </summary>
    public DateTime? CoberturaHasta { get; init; }

    /// <summary>
    /// Fecha de cancelación del contrato/venta en BD (Ventas.Ventas.FechaCancelacion), cuando aplica.
    /// </summary>
    public DateTime? FechaCancelacion { get; init; }
    public Guid IdClienteTipoContratante { get; init; }
    public Guid IdClienteTipoTitular { get; init; }
    public Guid? IdClienteConsulta { get; init; } // ID del cliente que se está consultando
    public string? NumeroCertificado { get; init; } // Número de certificado para consultar dependientes
    public int? IdContratoAffinity { get; init; } // ID del contrato en Affinity para consultar pagos e instalmentos

    /// <summary>
    /// Número de póliza persistido en la venta (Ventas.Ventas.NumeroPoliza); se expone en ficha cliente como identificador bajo el nombre del plan.
    /// </summary>
    public string? NumeroPoliza { get; init; }
    /// <summary>
    /// Estado de la venta en Affinity (Ventas.Ventas.EstadoAffinity, nvarchar(100), null).
    /// </summary>
    public string? EstadoAffinity { get; init; }
}
