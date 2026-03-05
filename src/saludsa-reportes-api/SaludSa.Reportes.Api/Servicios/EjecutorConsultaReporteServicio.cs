using Microsoft.AspNetCore.Mvc;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.Servicios;

/// <summary>
/// Servicio que ejecuta la consulta de reportes delegando al caso de uso,
/// registra auditoría y mapea el resultado a la respuesta HTTP correspondiente.
/// </summary>
public sealed class EjecutorConsultaReporteServicio : IEjecutorConsultaReporteServicio
{
    private const string ClaveError = "Error";
    private const string MensajeErrorServidor = "Error al procesar la solicitud";
    private const string ResultadoExitoso = "Exitoso";
    private const string ResultadoValidacionFallida = "ValidacionFallida";
    private const string ResultadoError = "Error";

    private readonly ILoggerPort _logger;
    private readonly IRegistradorAuditoriaExportacion _registradorAuditoria;

    /// <summary>
    /// Inicializa el servicio con logger y registrador de auditoría.
    /// </summary>
    /// <param name="logger">Logger para eventos.</param>
    /// <param name="registradorAuditoria">Registrador de auditoría para consultas.</param>
    public EjecutorConsultaReporteServicio(
        ILoggerPort logger,
        IRegistradorAuditoriaExportacion registradorAuditoria)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _registradorAuditoria = registradorAuditoria ?? throw new ArgumentNullException(nameof(registradorAuditoria));
    }

    /// <inheritdoc />
    public async Task<IActionResult> EjecutarAsync<TRequest, TItem>(
        TRequest request,
        Func<TRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<TItem>>> ejecutarConsulta,
        string nombreReporte,
        string tipoReporte,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuestaRepositorio = await ejecutarConsulta(request, pagina, tamanoPagina, cancellationToken);
            await _registradorAuditoria.RegistrarConsultaAsync(
                tipoReporte,
                null,
                request,
                respuestaRepositorio.TotalRegistros,
                ResultadoExitoso,
                null,
                cancellationToken);
            return CrearRespuestaExito(respuestaRepositorio);
        }
        catch (ArgumentException ex)
        {
            await _registradorAuditoria.RegistrarConsultaAsync(
                tipoReporte,
                null,
                request,
                null,
                ResultadoValidacionFallida,
                ex.Message,
                cancellationToken);
            _logger.Warning($"Validación fallida en consulta de {nombreReporte}", new Dictionary<string, string> { { ClaveError, ex.Message } });
            return CrearBadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            await _registradorAuditoria.RegistrarConsultaAsync(
                tipoReporte,
                null,
                request,
                null,
                ResultadoError,
                ex.Message,
                cancellationToken);
            _logger.Error($"Error al consultar {nombreReporte}", ex);
            var detalle = ObtenerMensajesExcepcion(ex);
            return CrearInternalServerError(MensajeErrorServidor, detalle);
        }
    }

    private static IActionResult CrearRespuestaExito<T>(RespuestaConsultaRepositorio<T> respuestaRepositorio)
    {
        var respuesta = RespuestaPaginadaHelper.CrearRespuestaDesdeRepositorio(respuestaRepositorio, null);
        if (respuesta is RespuestaApi<DatosPaginados<T>> respuestaPaginada)
            return new OkObjectResult(respuestaPaginada);
        if (respuesta is RespuestaApi<List<T>> respuestaSinPaginacion)
            return new OkObjectResult(respuestaSinPaginacion);
        return new ObjectResult(RespuestaApi.Error(500, "Error inesperado al construir la respuesta", (List<string>?)null)) { StatusCode = 500 };
    }

    private static BadRequestObjectResult CrearBadRequest(string mensaje)
    {
        var respuesta = RespuestaApi.Error(400, mensaje, (List<string>?)null);
        return new BadRequestObjectResult(respuesta);
    }

    private static ObjectResult CrearInternalServerError(string mensaje, List<string>? detalle = null)
    {
        var respuesta = RespuestaApi.Error(500, mensaje, detalle);
        return new ObjectResult(respuesta) { StatusCode = 500 };
    }

    /// <summary>
    /// Recorre la cadena de InnerException y recoge todos los mensajes para ver el error real (p. ej. SQL).
    /// </summary>
    private static List<string> ObtenerMensajesExcepcion(Exception ex)
    {
        var lista = new List<string>();
        var actual = ex;
        while (actual != null)
        {
            if (!string.IsNullOrWhiteSpace(actual.Message))
                lista.Add(actual.Message);
            actual = actual.InnerException;
        }
        return lista;
    }
}
