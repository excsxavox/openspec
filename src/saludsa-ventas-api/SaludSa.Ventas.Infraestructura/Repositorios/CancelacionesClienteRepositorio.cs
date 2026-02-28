using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de cancelaciones por cliente.
/// Puede integrarse con gRPC ConexionExterna (ObtenerCancelacionesCustomerSupport) cuando esté disponible.
/// </summary>
public class CancelacionesClienteRepositorio : ICancelacionesClienteRepositorio
{
    /// <summary>
    /// Obtiene las cancelaciones de un cliente
    /// </summary>
    public Task<List<CancelacionClienteDto>> ConsultarPorIdClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken = default)
    {
        // TOD-O: Llamar a ConexionExterna gRPC ObtenerCancelacionesCustomerSupport y mapear a CancelacionClienteDto
        return Task.FromResult(new List<CancelacionClienteDto>());
    }
}
