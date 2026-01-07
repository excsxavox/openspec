using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Repositorio para consultar datos de ventas y desempeño (agregados por vendedor) desde Microsoft Fabric
/// </summary>
public interface IVentasDesempenoRepositorio
{
    /// <summary>
    /// Obtiene las opciones de filtros disponibles
    /// </summary>
    Task<ReporteVentasDesempenoFiltrosDto> ObtenerFiltrosAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta ventas y desempeño con los filtros especificados (paginado)
    /// Retorna datos agregados por vendedor con métricas calculadas
    /// </summary>
    Task<(List<ReporteVentasDesempenoItemDto> Datos, int TotalRegistros)> ConsultarVentasDesempenoAsync(
        ReporteVentasDesempenoConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todas las ventas y desempeño para exportación (sin paginación)
    /// Retorna datos agregados por vendedor con métricas calculadas
    /// </summary>
    Task<List<ReporteVentasDesempenoItemDto>> ConsultarVentasDesempenoParaExportarAsync(
        ReporteVentasDesempenoExportarRequest request,
        CancellationToken cancellationToken = default);
}

