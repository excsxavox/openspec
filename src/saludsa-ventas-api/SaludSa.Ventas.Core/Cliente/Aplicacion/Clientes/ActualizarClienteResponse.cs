namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;

/// <summary>
/// Response para actualizar un cliente
/// </summary>
public record ActualizarClienteResponse(
    Guid IdClientes,
    DateTime? FechaModificacion);
