using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Dominio.Repositorios;

/// <summary>
/// Puerto de salida para consultar siniestros de un cliente.
/// </summary>
public interface ISiniestrosClienteRepositorio
{
    /// <summary>
    /// Obtiene los siniestros de un cliente.
    /// </summary>
    /// <param name="idCliente">ID del cliente.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de siniestros del cliente.</returns>
    Task<List<SiniestroClienteDto>> ConsultarPorIdClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken = default);
}
