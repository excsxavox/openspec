using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para consultar direcciones de bienes con seguro activo
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class DireccionesBienesActivasControlador : ControllerBase
{
    private static readonly Guid GuidDefaultDesarrollo = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private readonly ConsultarDireccionesBienesActivasCasoDeUso _consultarDireccionesBienesActivasCasoDeUso;

    public DireccionesBienesActivasControlador(
        ConsultarDireccionesBienesActivasCasoDeUso consultarDireccionesBienesActivasCasoDeUso)
    {
        _consultarDireccionesBienesActivasCasoDeUso = consultarDireccionesBienesActivasCasoDeUso 
            ?? throw new ArgumentNullException(nameof(consultarDireccionesBienesActivasCasoDeUso));
    }

    /// <summary>
    /// Consulta las direcciones de bienes con seguro activo para un cliente natural
    /// </summary>
    [HttpGet("direcciones-bienes-activas")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarDireccionesBienesActivasResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarDireccionesBienesActivas(
        [FromQuery] string numeroIdentificacion,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;

            var request = new ConsultarDireccionesBienesActivasRequest
            {
                NumeroIdentificacion = numeroIdentificacion ?? string.Empty,
                IdCompania = idCompania
            };

            var resultado = await _consultarDireccionesBienesActivasCasoDeUso.EjecutarAsync(
                request, cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al consultar direcciones de bienes activas", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Direcciones consultadas exitosamente");
        }
        catch (Exception ex)
        {
            return this.InternalServerError("Error interno al consultar direcciones de bienes activas", ex.Message);
        }
    }
}
