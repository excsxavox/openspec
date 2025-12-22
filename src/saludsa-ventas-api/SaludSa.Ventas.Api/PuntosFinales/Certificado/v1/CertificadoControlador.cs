using Microsoft.AspNetCore.Mvc;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Certificado.v1;

[ApiController]
[Route("api/ventas/v1/certificado")]
public class CertificadoControlador : ControllerBase
{
    private readonly GenerarCertificadoCasoDeUso _generarCertificadoCasoDeUso;
    private readonly ILogger<CertificadoControlador> _logger;

    public CertificadoControlador(
        GenerarCertificadoCasoDeUso generarCertificadoCasoDeUso,
        ILogger<CertificadoControlador> logger)
    {
        _generarCertificadoCasoDeUso = generarCertificadoCasoDeUso;
        _logger = logger;
    }

    /// <summary>
    /// Genera un certificado con datos reales del cliente
    /// </summary>
    /// <param name="request">Datos del cliente, plan y cuenta bancaria</param>
    /// <param name="cancellationToken"></param>
    /// <returns>HTML del certificado con variables reemplazadas</returns>
    [HttpPost("generar")]
    [ProducesResponseType(typeof(GenerarCertificadoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GenerarCertificado(
        [FromBody] GenerarCertificadoRequest request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Solicitud de generación de certificado para {Identificacion}",
            request.NumeroIdentificacion);

        var resultado = await _generarCertificadoCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (!resultado.EsExitoso)
        {
            _logger.LogWarning("Error al generar certificado: {Error}", resultado.Error);
            return BadRequest(new
            {
                esExitoso = false,
                mensaje = resultado.Error
            });
        }

        return Ok(new
        {
            esExitoso = true,
            datos = resultado.Valor,
            mensaje = "Certificado generado exitosamente"
        });
    }
}

