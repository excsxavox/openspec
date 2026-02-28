using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de siniestros por cliente.
/// Por defecto retorna lista vacía; puede extenderse con BD o servicio externo.
/// </summary>
public class SiniestrosClienteRepositorio : ISiniestrosClienteRepositorio
{
    /// <summary>
    /// Obtiene los siniestros de un cliente
    /// </summary>
    public Task<List<SiniestroClienteDto>> ConsultarPorIdClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken = default)
    {
        // TOD-O: Implementar consulta a BD o servicio externo cuando exista la fuente de datos
        return Task.FromResult(new List<SiniestroClienteDto>());
    }
}
