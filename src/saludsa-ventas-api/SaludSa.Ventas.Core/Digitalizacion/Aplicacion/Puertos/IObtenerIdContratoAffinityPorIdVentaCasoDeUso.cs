using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener el IdContratoAffinity de una venta por su identificador.
/// </summary>
public interface IObtenerIdContratoAffinityPorIdVentaCasoDeUso
{
    /// <summary>
    /// Obtiene el IdContratoAffinity asociado a la venta indicada.
    /// </summary>
    /// <param name="idVenta">ID de la venta.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con IdContratoAffinity; null si la venta no existe o no tiene contrato Affinity.</returns>
    Task<ObtenerIdContratoAffinityPorIdVentaResponse> EjecutarAsync(
        Guid idVenta,
        CancellationToken cancellationToken = default);
}

