using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Dominio.Repositorios;

/// <summary>
/// Puerto de salida para consultar controles de calidad de un cliente
/// </summary>
public interface IControlCalidadClienteRepositorio
{
    /// <summary>
    /// Obtiene los controles de calidad de un cliente
    /// </summary>
    /// <param name="idCliente">ID del cliente</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de controles de calidad</returns>
    Task<List<ControlCalidadClienteDto>> ConsultarPorIdClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken = default);
}
