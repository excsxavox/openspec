using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Contratos;

namespace SaludSa.Ventas.Nucleo.Venta.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para registrar una persona/venta en Affinity
/// Llama al endpoint POST /api/sales/person de Affinity
/// </summary>
public interface IRegistrarPersonaAffinityCasoDeUso
{
    /// <summary>
    /// Ejecuta el caso de uso para registrar una persona en Affinity
    /// </summary>
    /// <param name="request">Datos de la persona a registrar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado de la operación</returns>
    Task<RegistrarPersonaAffinityResultado> EjecutarAsync(
        RegistrarPersonaAffinityRequest request,
        CancellationToken cancellationToken = default);
}

