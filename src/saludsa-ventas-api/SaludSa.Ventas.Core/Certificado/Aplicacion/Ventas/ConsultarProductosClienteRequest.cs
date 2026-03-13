namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para consultar productos (planes/pólizas) de un cliente
/// </summary>
public record ConsultarProductosClienteRequest
{
    /// <summary>
    /// Número de identificación del cliente (opcional, si se proporciona solo retorna productos de ese cliente)
    /// </summary>
    public string? NumeroIdentificacion { get; init; }

    /// <summary>
    /// ID del cliente (opcional, alternativa a NumeroIdentificacion)
    /// </summary>
    public Guid? IdCliente { get; init; }

    /// <summary>
    /// Solo productos activos (default: false, retorna todos)
    /// </summary>
    public bool SoloActivos { get; init; } = false;

    /// <summary>
    /// ID de la compañía (sponsor) para filtrar. Cuando el usuario es sponsor con compañía asignada,
    /// se envía para devolver solo los productos de esa compañía. Opcional.
    /// </summary>
    public Guid? IdSponsor { get; init; }
}
