using Reportes.Aplicacion.Contratos;

namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Puerto para exportar a Excel el detalle de incentivos internacional: listado masivo + detalle por persona vía el mismo gRPC Ventas (códigos de incentivo distintos por llamada).
/// </summary>
public interface IExportarDetalleIncentivosInternacionalServicio
{
    /// <summary>
    /// Genera el Excel con columnas fijas, bloques dinámicos por catálogo de grupo de producto y totales por fila.
    /// </summary>
    /// <param name="request">Request de exportación; los filtros alinean con el POST de reporte de incentivos en Ventas (sin paginación en gRPC).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Bytes del archivo y cantidad de personas (filas del listado).</returns>
    Task<(byte[] ArchivoBytes, int TotalRegistros)> ExportarAsync(
        ExportarReporteRequest request,
        CancellationToken cancellationToken = default);
}
