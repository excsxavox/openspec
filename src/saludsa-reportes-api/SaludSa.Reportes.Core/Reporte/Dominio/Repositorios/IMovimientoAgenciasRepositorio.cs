using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Repositorio para consultar datos de movimientos de agencias desde Microsoft Fabric
/// </summary>
public interface IMovimientoAgenciasRepositorio
{
    /// <summary>
    /// Consulta movimientos de agencias con los filtros especificados (paginado)
    /// </summary>
    Task<(List<ReporteMovimientoAgenciasItemDto> Datos, int TotalRegistros)> ConsultarMovimientoAgenciasAsync(
        ReporteMovimientoAgenciasConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todos los movimientos de agencias para exportación (sin paginación)
    /// </summary>
    Task<List<ReporteMovimientoAgenciasItemDto>> ConsultarMovimientoAgenciasParaExportarAsync(
        ReporteMovimientoAgenciasExportarRequest request,
        CancellationToken cancellationToken = default);
}
