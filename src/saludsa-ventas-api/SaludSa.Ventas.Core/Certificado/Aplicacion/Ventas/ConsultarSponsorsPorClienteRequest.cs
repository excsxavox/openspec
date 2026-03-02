namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para consultar los sponsors (compañías) asociados a un cliente por su ID.
/// </summary>
public record ConsultarSponsorsPorClienteRequest
{
    /// <summary>
    /// ID del cliente (IdClientes en dominio).
    /// </summary>
    public Guid IdCliente { get; init; }
}
