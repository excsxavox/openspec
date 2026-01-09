namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;

/// <summary>
/// Request para eliminar (soft delete) un cliente
/// </summary>
public record EliminarClienteRequest(
    Guid IdClientes);
