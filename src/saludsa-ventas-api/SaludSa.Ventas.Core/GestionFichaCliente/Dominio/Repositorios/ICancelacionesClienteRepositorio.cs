using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Dominio.Repositorios;

/// <summary>
/// Puerto de salida para consultar cancelaciones de contrato de un cliente
/// </summary>
public interface ICancelacionesClienteRepositorio
{
    /// <summary>
    /// Obtiene las cancelaciones de un cliente
    /// </summary>
    /// <param name="idCliente">ID del cliente</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de cancelaciones</returns>
    Task<List<CancelacionClienteDto>> ConsultarPorIdClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken = default);
}
