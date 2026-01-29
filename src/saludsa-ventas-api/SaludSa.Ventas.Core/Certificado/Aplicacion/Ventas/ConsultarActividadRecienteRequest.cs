namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Dtos.ConsultarActividadReciente;

/// <summary>
/// Request para consultar actividad reciente de un cliente
/// </summary>
public record ConsultarActividadRecienteRequest
{
    /// <summary>
    /// ID del cliente (contratante o titular) para consultar su actividad
    /// </summary>
    public Guid? IdCliente { get; init; }

    /// <summary>
    /// ID del vendedor para consultar actividad de sus ventas
    /// </summary>
    public Guid? IdVendedor { get; init; }

    /// <summary>
    /// Cantidad máxima de registros a retornar (default: 10)
    /// </summary>
    public int Limite { get; init; } = 10;
}
