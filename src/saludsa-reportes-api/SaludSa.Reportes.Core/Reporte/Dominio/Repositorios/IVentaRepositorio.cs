using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Repositorio para consultar datos de ventas desde Microsoft Fabric
/// </summary>
public interface IVentaRepositorio
{
    /// <summary>
    /// Obtiene las opciones de filtros disponibles
    /// </summary>
    Task<ReporteVentasFiltrosDto> ObtenerFiltrosAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta ventas con los filtros especificados (paginado)
    /// </summary>
    Task<(List<ReporteVentasItemDto> Datos, int TotalRegistros)> ConsultarVentasAsync(
        ReporteVentasConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todas las ventas para exportación (sin paginación)
    /// </summary>
    Task<List<ReporteVentasItemDto>> ConsultarVentasParaExportarAsync(
        ReporteVentasExportarRequest request,
        CancellationToken cancellationToken = default);
}

