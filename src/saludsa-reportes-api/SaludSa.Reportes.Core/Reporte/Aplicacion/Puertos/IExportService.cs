using Reportes.Aplicacion.Contratos;

namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Puerto de salida para exportación de reportes a diferentes formatos.
/// </summary>
public interface IExportService
{
    /// <summary>
    /// Exporta un reporte al formato especificado.
    /// </summary>
    /// <typeparam name="TRequest">Tipo del request de filtros.</typeparam>
    /// <typeparam name="TItem">Tipo de los items de datos.</typeparam>
    /// <param name="tipoReporte">Tipo de reporte a exportar.</param>
    /// <param name="request">Request de exportación.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Archivo en bytes y cantidad de registros exportados (para auditoría).</returns>
    Task<(byte[] ArchivoBytes, int CantidadRegistros)> ExportAsync<TRequest, TItem>(
        TipoReporte tipoReporte,
        ExportarReporteRequest request,
        CancellationToken cancellationToken = default) where TRequest : class;
}
