using Reportes.Aplicacion.Contratos;

namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Puerto para exportar a Excel el resumen de incentivos internacional (dataset completo vía gRPC Ventas, sin paginación).
/// </summary>
public interface IExportarResumenIncentivosInternacionalServicio
{
    /// <summary>
    /// Genera el Excel con cabecera estándar de reportes y tabla pivot por vendedor y mes (comisión).
    /// </summary>
    /// <param name="request">Request de exportación; los filtros coinciden con el POST de Ventas <c>resumen-incentivos/consultar</c>.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Bytes del archivo y total de filas devueltas por la API (elementos del arreglo JSON).</returns>
    Task<(byte[] ArchivoBytes, int TotalRegistros)> ExportarAsync(
        ExportarReporteRequest request,
        CancellationToken cancellationToken = default);
}
