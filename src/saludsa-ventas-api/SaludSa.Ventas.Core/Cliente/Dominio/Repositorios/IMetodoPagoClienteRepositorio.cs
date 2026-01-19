using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

public interface IMetodoPagoClienteRepositorio
{
    Task<IEnumerable<MetodoPagoCliente>> ConsultarTodosAsync(
        ConsultarMetodosPagoClienteFiltros filtros,
        CancellationToken cancellationToken);

    Task<MetodoPagoCliente?> ObtenerPorIdAsync(
        Guid idMetodosPago,
        CancellationToken cancellationToken = default);

    Task<MetodoPagoCliente?> ObtenerPorIdConTrackingAsync(
        Guid idMetodosPago,
        CancellationToken cancellationToken = default);

    Task<MetodoPagoCliente> AgregarAsync(
        MetodoPagoCliente metodoPago,
        CancellationToken cancellationToken);

    Task<MetodoPagoCliente> ActualizarAsync(
        MetodoPagoCliente metodoPago,
        CancellationToken cancellationToken = default);
}

public class ConsultarMetodosPagoClienteFiltros
{
    public Guid? IdClientes { get; set; }
    public string? IdCatTipoMetodoPago { get; set; }
    public bool? Activo { get; set; }
}
