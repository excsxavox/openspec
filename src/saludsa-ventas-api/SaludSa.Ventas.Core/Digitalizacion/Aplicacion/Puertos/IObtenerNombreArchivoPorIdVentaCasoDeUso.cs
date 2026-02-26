using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener el nombre de archivo de digitalización por idVenta.
/// Resuelve la venta, toma IdContratoAffinity y consulta el nombre vía gRPC a Conexión Externa.
/// </summary>
public interface IObtenerNombreArchivoPorIdVentaCasoDeUso
{
    /// <summary>
    /// Obtiene el nombre de archivo de digitalización para la venta indicada.
    /// </summary>
    /// <param name="idVenta">ID de la venta.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con el nombre del archivo si existe; NombreArchivo null si la venta no tiene IdContratoAffinity o el servicio externo no retorna valor.</returns>
    Task<ObtenerNombreArchivoPorIdVentaResponse> EjecutarAsync(
        Guid idVenta,
        CancellationToken cancellationToken = default);
}
