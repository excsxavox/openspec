using Microsoft.AspNetCore.Mvc;
using Reportes.Aplicacion.Contratos;

namespace Reportes.Api.Servicios;

/// <summary>
/// Puerto de entrada que ejecuta la exportación de un reporte y devuelve el resultado HTTP correspondiente.
/// Encapsula la llamada al orquestador y el mapeo de <see cref="ExportacionReporteResultado"/> a <see cref="IActionResult"/>.
/// </summary>
public interface IEjecutorExportacionReporteServicio
{
    /// <summary>
    /// Ejecuta la exportación del reporte y devuelve el <see cref="IActionResult"/> apropiado (File, BadRequest o InternalServerError).
    /// </summary>
    /// <typeparam name="TRequest">Tipo del request de exportación.</typeparam>
    /// <typeparam name="TItem">Tipo del ítem del reporte.</typeparam>
    /// <param name="request">Request de exportación con filtros y nombre de archivo.</param>
    /// <param name="tipoReporte">Tipo de reporte a exportar.</param>
    /// <param name="nombreReporte">Nombre legible del reporte para logs.</param>
    /// <param name="tipoReporteAuditoria">Tipo de reporte para auditoría.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>El resultado HTTP correspondiente a la exportación.</returns>
    Task<IActionResult> EjecutarAsync<TRequest, TItem>(
        ExportarReporteRequest request,
        TipoReporte tipoReporte,
        string nombreReporte,
        string tipoReporteAuditoria,
        CancellationToken cancellationToken = default) where TRequest : class;
}
