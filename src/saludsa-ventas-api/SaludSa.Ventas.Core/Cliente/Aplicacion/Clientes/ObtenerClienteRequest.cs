namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;

/// <summary>
/// Request para obtener un cliente por ID
/// </summary>
public record ObtenerClienteRequest(
    Guid IdClientes);
