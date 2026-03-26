namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;

/// <summary>
/// Response para crear un cliente
/// </summary>
public record CrearClienteResponse(
    Guid IdClientes,
    Guid IdIntervinientes,
    DateTime? FechaCreacion);
