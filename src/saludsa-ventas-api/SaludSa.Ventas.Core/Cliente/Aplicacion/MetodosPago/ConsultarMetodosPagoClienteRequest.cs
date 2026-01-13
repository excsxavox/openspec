namespace SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;

public record ConsultarMetodosPagoClienteRequest
{
    public System.Guid? IdClientes { get; init; }
    public string? IdCatTipoMetodoPago { get; init; }
    public bool? Activo { get; init; }
}
