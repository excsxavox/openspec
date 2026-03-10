using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener dependientes desde Affinity API (GET /api/dependents/{contract_id} o por certificado).
/// </summary>
public interface IObtenerDependientesAffinityCasoDeUso : ICasoDeUso<string, List<DependienteAffinityDto>>
{
    /// <summary>
    /// Obtiene los dependientes por ID de contrato Affinity (contract_id).
    /// </summary>
    /// <param name="contractId">ID del contrato en Affinity</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de dependientes del contrato</returns>
    Task<List<DependienteAffinityDto>> EjecutarPorContratoAsync(
        int contractId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los dependientes por IdAffinity del cliente (Clientes.IdAffinity / client_id en Affinity).
    /// </summary>
    /// <param name="clientIdAffinity">ID del cliente en Affinity</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de dependientes del cliente</returns>
    Task<List<DependienteAffinityDto>> EjecutarPorClienteAsync(
        int clientIdAffinity,
        CancellationToken cancellationToken = default);
}
