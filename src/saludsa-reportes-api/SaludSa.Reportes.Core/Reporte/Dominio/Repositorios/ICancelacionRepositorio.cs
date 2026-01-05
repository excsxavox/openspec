using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Repositorio para consultar datos de cancelaciones desde Microsoft Fabric
/// </summary>
public interface ICancelacionRepositorio
{
    /// <summary>
    /// Obtiene las opciones de filtros disponibles
    /// </summary>
    Task<ReporteCancelacionesFiltrosDto> ObtenerFiltrosAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta cancelaciones con los filtros especificados (paginado)
    /// </summary>
    Task<(List<ReporteCancelacionesItemDto> Datos, int TotalRegistros)> ConsultarCancelacionesAsync(
        ReporteCancelacionesConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todas las cancelaciones para exportación (sin paginación)
    /// </summary>
    Task<List<ReporteCancelacionesItemDto>> ConsultarCancelacionesParaExportarAsync(
        ReporteCancelacionesExportarRequest request,
        CancellationToken cancellationToken = default);
}

