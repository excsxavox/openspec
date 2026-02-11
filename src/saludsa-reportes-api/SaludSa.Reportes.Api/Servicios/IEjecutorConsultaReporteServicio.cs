using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace Reportes.Api.Servicios;

/// <summary>
/// Puerto de entrada que ejecuta la consulta de un reporte y devuelve el resultado HTTP correspondiente.
/// Encapsula la llamada a la consulta, auditoría y mapeo a <see cref="IActionResult"/>.
/// </summary>
public interface IEjecutorConsultaReporteServicio
{
    /// <summary>
    /// Ejecuta la consulta del reporte y devuelve el <see cref="IActionResult"/> apropiado (Ok, BadRequest o InternalServerError).
    /// </summary>
    /// <typeparam name="TRequest">Tipo del request de consulta.</typeparam>
    /// <typeparam name="TItem">Tipo del ítem del reporte.</typeparam>
    /// <param name="request">Request de consulta.</param>
    /// <param name="ejecutarConsulta">Delegado que ejecuta la consulta.</param>
    /// <param name="nombreReporte">Nombre legible del reporte para logs.</param>
    /// <param name="tipoReporte">Tipo de reporte para auditoría.</param>
    /// <param name="pagina">Página opcional para paginación.</param>
    /// <param name="tamanoPagina">Tamaño de página opcional.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>El resultado HTTP correspondiente a la consulta.</returns>
    Task<IActionResult> EjecutarAsync<TRequest, TItem>(
        TRequest request,
        Func<TRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<TItem>>> ejecutarConsulta,
        string nombreReporte,
        string tipoReporte,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default);
}
