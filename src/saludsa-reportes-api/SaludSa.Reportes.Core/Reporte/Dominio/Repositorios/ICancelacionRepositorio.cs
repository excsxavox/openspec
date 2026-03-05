using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Repositorio para consultar datos de cancelaciones desde Microsoft Fabric
/// </summary>
public interface ICancelacionRepositorio
{
    /// <summary>
    /// Consulta cancelaciones con los filtros especificados (paginado)
    /// </summary>
    Task<(List<ReporteCancelacionesItemDto> Datos, int TotalRegistros)> ConsultarCancelacionesAsync(
        ReporteCancelacionesFiltrosRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todas las cancelaciones para exportación (sin paginación)
    /// </summary>
    Task<List<ReporteCancelacionesItemDto>> ConsultarCancelacionesParaExportarAsync(
        ReporteCancelacionesFiltrosRequest request,
        CancellationToken cancellationToken = default);
}

