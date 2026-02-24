namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Puerto de salida para obtener el nombre de archivo de digitalización por IdContratoAffinity (servicio externo getFileName).
/// </summary>
public interface IObtenerNombreArchivoDigitalizacionServicio
{
    /// <summary>
    /// Obtiene el nombre de archivo de digitalización para el contrato indicado.
    /// </summary>
    /// <param name="contractId">ID del contrato (IdContratoAffinity de la venta).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Nombre del archivo si la operación fue exitosa; null en caso contrario o si falla la llamada.</returns>
    Task<string?> ObtenerNombreArchivoAsync(
        int contractId,
        CancellationToken cancellationToken = default);
}
