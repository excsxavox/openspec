using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Puerto de salida para consultas del Reporte de Detalle de Pagos.
/// Consulta, exportación y totales: sl_rp_liquidacion_detalle_pago_producto.
/// Detalle de Pagos Grupales: sl_rp_detalle_pagos_por_producto.
/// </summary>
public interface IDetallePagosRepositorio
{
    /// <summary>
    /// Consulta detalle de pagos con paginación.
    /// </summary>
    /// <param name="request">Criterios de la consulta (fechas)</param>
    /// <param name="fechaDesde">Fecha desde para filtro por CMP_FECHA_PAGADA (opcional)</param>
    /// <param name="fechaHasta">Fecha hasta para filtro por CMP_FECHA_PAGADA</param>
    /// <param name="pagina">Página solicitada (base 1)</param>
    /// <param name="tamanoPagina">Cantidad de registros por página</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ítems y total de registros</returns>
    Task<(List<ReporteDetallePagosItemDto> Datos, int TotalRegistros)> ConsultarDetallePagosAsync(
        ReporteDetallePagosConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Materializa todos los registros de detalle de pagos para exportación (flujo HTTP de exportar, no la consulta paginada):
    /// conteo total y lectura completa por ventana de <c>CMP_FECHA_PAGADA</c> ordenada descendente (sin OFFSET/FETCH por ventana).
    /// Sin <c>fechaDesde</c>, una sola consulta. Con <c>fechaDesde</c>, ventanas de tres meses en paralelo (grado máximo desde configuración),
    /// un contexto por ventana, y fusión en orden global descendente.
    /// </summary>
    /// <param name="fechaDesde">Fecha desde para filtro por CMP_FECHA_PAGADA (opcional)</param>
    /// <param name="fechaHasta">Fecha hasta para filtro por CMP_FECHA_PAGADA</param>
    Task<List<ReporteDetallePagosItemDto>> ConsultarDetallePagosParaExportarAsync(
        ReporteDetallePagosExportarRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los totales agregados (tabla sl_rp_liquidacion_detalle_pago_producto, CMP_FECHA_PAGADA, ID_SPONSOR, ID_JSON).
    /// </summary>
    Task<ReporteDetallePagosTotalesAgregadosDto> ObtenerTotalesDetallePagosAsync(
        ReporteDetallePagosConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta el reporte Detalle de Pagos Grupales (sl_rp_detalle_pagos_por_producto): grupos por producto/plan y fila TOTAL.
    /// La tabla no incluye columnas de zonificación ni de grupo de producto; esos criterios del request no filtran el resultado.
    /// </summary>
    /// <param name="request">Filtros de sponsors, productos y planes; las fechas del request no se leen aquí (el día efectivo llega en <paramref name="fechaDesde"/>).</param>
    /// <param name="fechaDesde">Primer día del mes de consulta (el caso de uso normaliza <see cref="ReporteDetallePagosConsultaRequest.FechaDesde"/> al día 1) para FECHA_VENTA y FECHA_CANCELACION.</param>
    /// <param name="pagina">Página (opcional).</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional).</param>
    Task<(List<ReporteDetallePagosGrupalesItemDto> Datos, int TotalRegistros)> ConsultarDetallePagosGrupalesAsync(
        ReporteDetallePagosConsultaRequest request,
        DateTime fechaDesde,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Filas al detalle (por titular) para la segunda hoja del Excel de Detalle de Pagos Grupales.
    /// Mismos filtros que <see cref="ConsultarDetallePagosGrupalesAsync"/> sin agregación; orden por identificación.
    /// </summary>
    /// <param name="request">Criterios (sponsors, productos, planes, filtros dinámicos).</param>
    /// <param name="fechaDesde">Primer día del mes de consulta (normalizado en el caso de uso).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de filas para exportación.</returns>
    Task<List<ReporteDetallePagosGrupalesDetalleFilaDto>> ConsultarDetallePagosGrupalesFilasDetalleAsync(
        ReporteDetallePagosConsultaRequest request,
        DateTime fechaDesde,
        CancellationToken cancellationToken = default);
}
