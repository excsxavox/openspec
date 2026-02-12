using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Repositorio para consultar datos de digitalización desde Microsoft Fabric
/// </summary>
public interface IDigitalizacionRepositorio
{
    /// <summary>
    /// Consulta digitalizaciones con los filtros especificados (paginado)
    /// </summary>
    Task<(List<ReporteDigitalizacionItemDto> Datos, int TotalRegistros)> ConsultarDigitalizacionAsync(
        ReporteDigitalizacionConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todas las digitalizaciones para exportación (sin paginación)
    /// </summary>
    Task<List<ReporteDigitalizacionItemDto>> ConsultarDigitalizacionParaExportarAsync(
        ReporteDigitalizacionExportarRequest request,
        CancellationToken cancellationToken = default);
}
