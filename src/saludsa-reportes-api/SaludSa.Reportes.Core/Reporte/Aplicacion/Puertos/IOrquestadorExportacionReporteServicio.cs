using Reportes.Aplicacion.Contratos;

namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Puerto que orquesta la exportación de reportes: validación, generación del archivo y auditoría.
/// Permite extraer la lógica del controlador a un servicio dedicado.
/// </summary>
public interface IOrquestadorExportacionReporteServicio
{
    /// <summary>
    /// Ejecuta la exportación del reporte con validación, generación de archivo y auditoría.
    /// </summary>
    /// <typeparam name="TRequest">Tipo del request de filtros</typeparam>
    /// <typeparam name="TItem">Tipo de los items de datos</typeparam>
    /// <param name="request">Request de exportación</param>
    /// <param name="tipoReporte">Tipo de reporte a exportar</param>
    /// <param name="nombreReporte">Nombre descriptivo del reporte (para logs)</param>
    /// <param name="tipoReporteAuditoria">Tipo de reporte para auditoría</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado con archivo o mensaje de error</returns>
    Task<ExportacionReporteResultado> EjecutarExportacionAsync<TRequest, TItem>(
        ExportarReporteRequest request,
        TipoReporte tipoReporte,
        string nombreReporte,
        string tipoReporteAuditoria,
        CancellationToken cancellationToken = default) where TRequest : class;
}
