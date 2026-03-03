using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Puerto de salida para consultas del Reporte de Detalle de Pagos (tabla sl_rp_detalle_pagos).
/// </summary>
public interface IDetallePagosRepositorio
{
    /// <summary>
    /// Consulta detalle de pagos con paginación.
    /// </summary>
    /// <param name="request">Criterios de la consulta (fechas)</param>
    /// <param name="fechaDesde">Fecha desde para filtro por FECHA_EFECTIVA_PAGO (opcional)</param>
    /// <param name="fechaHasta">Fecha hasta para filtro por FECHA_EFECTIVA_PAGO</param>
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
    /// Consulta todos los registros de detalle de pagos para exportación (sin límite).
    /// </summary>
    Task<List<ReporteDetallePagosItemDto>> ConsultarDetallePagosParaExportarAsync(
        ReporteDetallePagosExportarRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los totales agregados del reporte de detalle de pagos para el período y filtros indicados.
    /// </summary>
    Task<ReporteDetallePagosTotalesDto> ObtenerTotalesDetallePagosAsync(
        ReporteDetallePagosConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default);
}
