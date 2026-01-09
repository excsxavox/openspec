namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;

/// <summary>
/// Response para consulta de clientes
/// </summary>
public record ConsultarClientesResponse(
    List<ClienteDto> Clientes);
