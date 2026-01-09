namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;

/// <summary>
/// Response para eliminar un cliente
/// </summary>
public record EliminarClienteResponse(
    Guid IdClientes,
    DateTime FechaEliminacion);
