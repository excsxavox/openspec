namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para consultar direcciones de bienes con seguro activo
/// </summary>
public record ConsultarDireccionesBienesActivasRequest
{
    /// <summary>
    /// Número de identificación del cliente
    /// </summary>
    public string NumeroIdentificacion { get; init; } = string.Empty;

    /// <summary>
    /// ID de la compañía
    /// </summary>
    public Guid IdCompania { get; init; }
}
