using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Contratos;

namespace SaludSa.Ventas.Nucleo.Venta.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para registrar una propiedad/venta en Affinity
/// Llama al endpoint POST /api/sales/property de Affinity
/// </summary>
public interface IRegistrarPropiedadAffinityCasoDeUso
{
    /// <summary>
    /// Ejecuta el caso de uso para registrar una propiedad en Affinity
    /// </summary>
    /// <param name="request">Datos de la propiedad a registrar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado de la operación</returns>
    Task<RegistrarPropiedadAffinityResultado> EjecutarAsync(
        RegistrarPropiedadAffinityRequest request,
        CancellationToken cancellationToken = default);
}

