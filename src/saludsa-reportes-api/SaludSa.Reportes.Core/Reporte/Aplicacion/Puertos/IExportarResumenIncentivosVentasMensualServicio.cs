using Reportes.Aplicacion.Contratos;

namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Puerto para exportar a Excel el resumen mensual de incentivos por ventas (dataset completo vía gRPC Ventas, sin paginación).
/// </summary>
public interface IExportarResumenIncentivosVentasMensualServicio
{
    /// <summary>
    /// Genera el Excel con cabecera estándar de reportes y tabla de filas (misma forma de datos que el POST de Ventas).
    /// </summary>
    /// <param name="request">Request de exportación; <c>filtros</c> debe coincidir con el body de <c>resumen-incentivos-ventas/consultar</c>.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Bytes del archivo y total de filas devueltas.</returns>
    Task<(byte[] ArchivoBytes, int TotalRegistros)> ExportarAsync(
        ExportarReporteRequest request,
        CancellationToken cancellationToken = default);
}
