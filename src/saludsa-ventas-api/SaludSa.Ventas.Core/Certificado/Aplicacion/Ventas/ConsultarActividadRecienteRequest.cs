namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para consultar la actividad reciente de un cliente.
/// </summary>
public record ConsultarActividadRecienteRequest
{
    /// <summary>
    /// ID del cliente.
    /// </summary>
    public Guid IdCliente { get; init; }

    /// <summary>
    /// Cantidad máxima de registros a retornar.
    /// </summary>
    public int Limite { get; init; }
}
