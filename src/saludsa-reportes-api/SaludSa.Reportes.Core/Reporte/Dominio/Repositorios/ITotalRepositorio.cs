using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Repositorio para consultar datos del Reporte Total desde Microsoft Fabric
/// </summary>
public interface ITotalRepositorio
{
    /// <summary>
    /// Consulta totales con los filtros especificados (paginado)
    /// </summary>
    Task<(List<ReporteTotalItemDto> Datos, int TotalRegistros)> ConsultarTotalesAsync(
        ReporteTotalConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todos los totales para exportación (sin paginación)
    /// </summary>
    Task<List<ReporteTotalItemDto>> ConsultarTotalesParaExportarAsync(
        ReporteTotalExportarRequest request,
        CancellationToken cancellationToken = default);
}

