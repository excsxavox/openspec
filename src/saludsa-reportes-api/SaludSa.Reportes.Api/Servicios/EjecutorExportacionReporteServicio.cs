using Microsoft.AspNetCore.Mvc;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace Reportes.Api.Servicios;

/// <summary>
/// Servicio que ejecuta la exportación de reportes delegando al orquestador
/// y mapea el resultado a la respuesta HTTP correspondiente.
/// Retorna JSON con fileName y content (base64) para que el frontend no dependa de headers CORS.
/// </summary>
public sealed class EjecutorExportacionReporteServicio : IEjecutorExportacionReporteServicio
{
    private const string MensajeErrorValidacionExportacionTexto = "Error de validación en exportación";
    private const string MensajeErrorServidor = "Error al procesar la solicitud";

    private readonly IOrquestadorExportacionReporteServicio _orquestador;

    /// <summary>
    /// Inicializa el servicio con el orquestador de exportación.
    /// </summary>
    /// <param name="orquestador">Orquestador que realiza la exportación y auditoría.</param>
    public EjecutorExportacionReporteServicio(IOrquestadorExportacionReporteServicio orquestador)
    {
        _orquestador = orquestador ?? throw new ArgumentNullException(nameof(orquestador));
    }

    /// <inheritdoc />
    public async Task<IActionResult> EjecutarAsync<TRequest, TItem>(
        ExportarReporteRequest request,
        TipoReporte tipoReporte,
        string nombreReporte,
        string tipoReporteAuditoria,
        CancellationToken cancellationToken = default) where TRequest : class
    {
        var resultado = await _orquestador.EjecutarExportacionAsync<TRequest, TItem>(
            request,
            tipoReporte,
            nombreReporte,
            tipoReporteAuditoria,
            cancellationToken);

        if (resultado.EsExitoso)
        {
            var contenidoBase64 = Convert.ToBase64String(resultado.ArchivoBytes!);
            var data = new ExportarReporteRespuestaDto(resultado.NombreArchivo!, contenidoBase64);
            return new OkObjectResult(RespuestaApi<ExportarReporteRespuestaDto>.Exito(data, "Exportación exitosa"));
        }

        if (resultado.EsErrorValidacion)
        {
            var respuesta = RespuestaApi.Error(400, resultado.ErrorMensaje ?? MensajeErrorValidacionExportacionTexto, (List<string>?)null);
            return new BadRequestObjectResult(respuesta);
        }

        var respuestaError = RespuestaApi.Error(500, resultado.ErrorMensaje ?? MensajeErrorServidor, (List<string>?)null);
        return new ObjectResult(respuestaError) { StatusCode = 500 };
    }
}
