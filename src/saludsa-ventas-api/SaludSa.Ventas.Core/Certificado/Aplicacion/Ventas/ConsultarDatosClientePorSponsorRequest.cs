namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para consultar datos de clientes agrupados por sponsor
/// </summary>
public record ConsultarDatosClientePorSponsorRequest
{
    /// <summary>
    /// Número de identificación del cliente (opcional, si se proporciona solo retorna ese cliente)
    /// </summary>
    public string? NumeroIdentificacion { get; init; }

    /// <summary>
    /// ID del sponsor para filtrar (opcional, si se proporciona solo retorna clientes de ese sponsor)
    /// </summary>
    public Guid? IdSponsor { get; init; }
}
