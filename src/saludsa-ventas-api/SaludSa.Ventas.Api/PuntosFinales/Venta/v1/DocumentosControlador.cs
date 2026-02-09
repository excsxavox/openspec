using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Excepciones;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para operaciones de documentos asociados a ventas
/// </summary>
[ApiController]
[Route("api/ventas/v1/documentos")]
[Produces("application/json")]
public class DocumentosControlador : VentasControladorBase
{
    private readonly IObtenerPdfDocumentoPorIdVentasCasoDeUso _obtenerPdfDocumentoPorIdVentasCasoDeUso;

    public DocumentosControlador(
        ILoggerPort loggerEventGrid,
        IObtenerPdfDocumentoPorIdVentasCasoDeUso obtenerPdfDocumentoPorIdVentasCasoDeUso)
        : base(loggerEventGrid)
    {
        _obtenerPdfDocumentoPorIdVentasCasoDeUso = obtenerPdfDocumentoPorIdVentasCasoDeUso
            ?? throw new ArgumentNullException(nameof(obtenerPdfDocumentoPorIdVentasCasoDeUso));
    }

    /// <summary>
    /// Obtiene el PDF del documento asociado a la venta desde Ventas.Documentos (campo Repositorio) y lo devuelve en Base64 para visualización en el frontend
    /// </summary>
    /// <param name="idVentas">ID de la venta</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Contenido del PDF en Base64 y nombre del archivo</returns>
    [HttpGet("pdf")]
    [ProducesResponseType(typeof(RespuestaApi<PdfDocumentoBase64Respuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerPdfPorIdVentas(
        [FromQuery] Guid idVentas,
        CancellationToken cancellationToken = default)
    {
        if (idVentas == Guid.Empty)
        {
            return this.BadRequest("El parámetro IdVentas es requerido y no puede ser un GUID vacío.");
        }

        try
        {
            var resultado = await _obtenerPdfDocumentoPorIdVentasCasoDeUso.EjecutarAsync(idVentas, cancellationToken);
            return this.Ok(resultado, "Documento PDF obtenido correctamente.");
        }
        catch (DocumentoNoEncontradoExcepcion ex)
        {
            return this.NotFound(ex.Message);
        }
        catch (PdfNoDisponibleExcepcion ex)
        {
            return new ObjectResult(RespuestaApi.Error(503, ex.Message, (List<string>?)null))
            {
                StatusCode = 503
            };
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "obtener documento PDF");
        }
        catch (Exception ex)
        {
            return ManejarErrorGeneral(ex, "obtener documento PDF por IdVentas",
                new Dictionary<string, string> { { "IdVentas", idVentas.ToString() } });
        }
    }
}
