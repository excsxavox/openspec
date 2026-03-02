namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

/// <summary>
/// DTO que representa un siniestro asociado a un cliente.
/// </summary>
public record SiniestroClienteDto(
    Guid Id,
    Guid IdCliente,
    string? NumeroSiniestro,
    string? Descripcion,
    DateTime? FechaSiniestro);
