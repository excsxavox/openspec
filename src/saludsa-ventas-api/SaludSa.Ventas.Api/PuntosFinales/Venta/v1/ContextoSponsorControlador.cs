using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para obtener el contexto del sponsor (logo y nombre) usado en el header de la página Ventas.
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class ContextoSponsorControlador : ControllerBase
{
    private readonly IServicioCompania _servicioCompania;

    /// <summary>
    /// Constructor
    /// </summary>
    public ContextoSponsorControlador(IServicioCompania servicioCompania)
    {
        _servicioCompania = servicioCompania ?? throw new ArgumentNullException(nameof(servicioCompania));
    }

    /// <summary>
    /// Obtiene el logo y nombre del sponsor/compañía por idAffinity o idCompania (tabla Companias).
    /// </summary>
    /// <param name="idAffinity">IdAffinity del sponsor (prioridad si se envía).</param>
    /// <param name="idCompania">IdCompania/IdTenant (se usa si no se envía idAffinity).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>LogoUrl y NombreSponsor para el header de Ventas.</returns>
    [HttpGet("contexto-sponsor")]
    [ProducesResponseType(typeof(RespuestaApi<ContextoSponsorDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerContextoSponsor(
        [FromQuery] int? idAffinity = null,
        [FromQuery] string? idCompania = null,
        CancellationToken cancellationToken = default)
    {
        Guid? idCompaniaGuid = null;
        if (!string.IsNullOrWhiteSpace(idCompania) && Guid.TryParse(idCompania.Trim(), out var parsed))
        {
            idCompaniaGuid = parsed;
        }

        var resultado = await _servicioCompania.ObtenerContextoSponsorAsync(idAffinity, idCompaniaGuid, cancellationToken);

        if (resultado.EsFallido)
        {
            if (resultado.Error.Contains("Se requiere", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(RespuestaApi.Error(400, resultado.Error, (List<string>?)null));
            }

            return StatusCode(500, RespuestaApi.Error(500, "Error al obtener contexto del sponsor", resultado.Error));
        }

        var data = resultado.Valor ?? new ContextoSponsorDto();
        return Ok(RespuestaApi<ContextoSponsorDto>.Exito(data, "Operación exitosa"));
    }
}
