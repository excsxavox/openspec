using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Repositorio para consultar datos de requerimientos desde Microsoft Fabric
/// </summary>
public interface IRequerimientosRepositorio
{
    /// <summary>
    /// Consulta requerimientos con los filtros especificados (paginado)
    /// </summary>
    Task<(List<ReporteRequerimientosItemDto> Datos, int TotalRegistros)> ConsultarRequerimientosAsync(
        ReporteRequerimientosConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todos los requerimientos para exportación (sin paginación)
    /// </summary>
    Task<List<ReporteRequerimientosItemDto>> ConsultarRequerimientosParaExportarAsync(
        ReporteRequerimientosExportarRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// [DIAGNÓSTICO] Prueba cada tabla/columna del flujo para aislar el error "String to Int16".
    /// </summary>
    Task<object> EjecutarDiagnosticoCastAsync(CancellationToken cancellationToken = default);
}
