using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.Certificado.v1;

/// <summary>
/// Controlador adaptador para la generación de certificados
/// Responsabilidad única: adaptar requests HTTP a casos de uso y retornar respuestas HTTP
/// </summary>
[ApiController]
[Route("api/ventas/v1/certificado")]
public class CertificadoControlador : ControllerBase
{
    private const string MensajeErrorIndeterminado = "Error indeterminado al generar certificado";
    private const string ContentTypePdf = "application/pdf";
    
    private readonly IOrquestarGeneracionCertificadoCasoDeUso _orquestarGeneracionCertificadoCasoDeUso;

    public CertificadoControlador(
        IOrquestarGeneracionCertificadoCasoDeUso orquestarGeneracionCertificadoCasoDeUso)
    {
        _orquestarGeneracionCertificadoCasoDeUso = orquestarGeneracionCertificadoCasoDeUso;
    }

    /// <summary>
    /// Genera un certificado desde una venta existente.
    /// Solo requiere el ID de la venta.
    /// Todos los demás datos se obtienen automáticamente desde la base de datos.
    /// El IdAffinity se obtiene desde CompaniaNegocio usando el IdCompania de la venta mediante gRPC.
    /// Se consulta el catálogo de planes para determinar si usar registrar-persona o registrar-bienes.
    /// </summary>
    [HttpPost("generar")]
    [ProducesResponseType(typeof(GenerarCertificadoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GenerarCertificado(
        [FromBody] GenerarCertificadoDesdeVentaRequest request,
        CancellationToken cancellationToken)
    {
        var idUsuario = User.ObtenerIdUsuario();
        var resultado = await _orquestarGeneracionCertificadoCasoDeUso.EjecutarDesdeVentaConRegistroAsync(
            request,
            idUsuario,
            cancellationToken);

        return ProcesarResultadoCertificado(resultado);
    }

    /// <summary>
    /// Genera un certificado desde una venta existente.
    /// Solo requiere el ID de la venta.
    /// Todos los demás datos se obtienen automáticamente desde la base de datos.
    /// El IdAffinity se obtiene desde CompaniaNegocio usando el IdCompania de la venta mediante gRPC.
    /// </summary>
    [HttpPost("generar-desde-venta")]
    [ProducesResponseType(typeof(GenerarCertificadoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GenerarCertificadoDesdeVenta(
        [FromBody] GenerarCertificadoDesdeVentaRequest request,
        CancellationToken cancellationToken)
    {
        var resultado = await _orquestarGeneracionCertificadoCasoDeUso.EjecutarDesdeVentaAsync(
            request,
            cancellationToken);

        return ProcesarResultadoCertificado(resultado);
    }

    /// <summary>
    /// Procesa el resultado del caso de uso y retorna la respuesta HTTP apropiada
    /// </summary>
    private IActionResult ProcesarResultadoCertificado(OrquestarGeneracionCertificadoResponse resultado)
    {
        if (!resultado.EsExitoso)
        {
            return BadRequest(new { esExitoso = false, mensaje = resultado.Mensaje });
        }

        if (resultado.PdfBytes != null)
        {
            return File(resultado.PdfBytes, ContentTypePdf, resultado.NombreArchivoPdf);
        }

        if (resultado.CertificadoGenerado != null)
        {
            return Ok(new
            {
                esExitoso = true,
                datos = resultado.CertificadoGenerado,
                mensaje = resultado.Mensaje
            });
        }

        return StatusCode(
            StatusCodes.Status500InternalServerError,
            new { esExitoso = false, mensaje = MensajeErrorIndeterminado });
    }
}
