using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Repositorio para consultar datos de siniestros desde Microsoft Fabric
/// </summary>
public interface ISiniestrosRepositorio
{
    /// <summary>
    /// Consulta siniestros con los filtros especificados (paginado)
    /// </summary>
    Task<(List<ReporteSiniestrosItemDto> Datos, int TotalRegistros)> ConsultarSiniestrosAsync(
        ReporteSiniestrosConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todos los siniestros para exportación (sin paginación)
    /// </summary>
    Task<List<ReporteSiniestrosItemDto>> ConsultarSiniestrosParaExportarAsync(
        ReporteSiniestrosExportarRequest request,
        CancellationToken cancellationToken = default);
}
