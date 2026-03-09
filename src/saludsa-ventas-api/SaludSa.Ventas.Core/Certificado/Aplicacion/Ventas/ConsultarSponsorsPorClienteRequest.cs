namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para consultar los sponsors (compañías) asociados a un cliente por ID o por número de identificación.
/// </summary>
public record ConsultarSponsorsPorClienteRequest
{
    /// <summary>
    /// ID del cliente (IdClientes en dominio). Opcional si se proporciona <see cref="NumeroIdentificacion"/>.
    /// </summary>
    public Guid? IdCliente { get; init; }

    /// <summary>
    /// Número de identificación del cliente (cédula). Opcional si se proporciona <see cref="IdCliente"/>.
    /// Se resuelve a IdCliente vía Interviniente para consultar sponsors.
    /// </summary>
    public string? NumeroIdentificacion { get; init; }
}
