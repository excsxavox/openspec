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
    private readonly IOrquestarGeneracionCertificadoCasoDeUso _orquestarGeneracionCertificadoCasoDeUso;

    public CertificadoControlador(
        IOrquestarGeneracionCertificadoCasoDeUso orquestarGeneracionCertificadoCasoDeUso)
    {
        _orquestarGeneracionCertificadoCasoDeUso = orquestarGeneracionCertificadoCasoDeUso;
    }

    /// <summary>
    /// Genera un certificado con datos reales del cliente
    /// </summary>
    [HttpPost("generar")]
    [ProducesResponseType(typeof(GenerarCertificadoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GenerarCertificado(
        [FromBody] GenerarCertificadoRequest request,
        CancellationToken cancellationToken)
    {
        // Obtener idAffinity del token
        var idAffinityDelToken = User.ObtenerIdAffinity();

        // Orquestar el caso de uso
        var resultado = await _orquestarGeneracionCertificadoCasoDeUso.EjecutarAsync(
            request,
            idAffinityDelToken,
            cancellationToken);

        // Si no fue exitoso, retornar error
        if (!resultado.EsExitoso)
        {
            return BadRequest(new { esExitoso = false, mensaje = resultado.Mensaje });
        }

        // Si hay PDF, retornar como archivo
        if (resultado.PdfBytes != null)
        {
            return File(resultado.PdfBytes, "application/pdf", resultado.NombreArchivoPdf);
        }

        // Si hay certificado generado (HTML), retornar como JSON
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
            new { esExitoso = false, mensaje = "Error indeterminado al generar certificado" });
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
        // Orquestar el caso de uso desde venta
        // El IdAffinity se obtiene automáticamente desde CompaniaNegocio mediante gRPC
        var resultado = await _orquestarGeneracionCertificadoCasoDeUso.EjecutarDesdeVentaAsync(
            request,
            cancellationToken);

        // Si no fue exitoso, retornar error
        if (!resultado.EsExitoso)
        {
            return BadRequest(new { esExitoso = false, mensaje = resultado.Mensaje });
        }

        // Si hay PDF, retornar como archivo
        if (resultado.PdfBytes != null)
        {
            return File(resultado.PdfBytes, "application/pdf", resultado.NombreArchivoPdf);
        }

        // Si hay certificado generado (HTML), retornar como JSON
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
            new { esExitoso = false, mensaje = "Error indeterminado al generar certificado" });
    }
}
