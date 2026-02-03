using Microsoft.AspNetCore.Mvc;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;

namespace SaludSa.Digitalizacion.Api.PuntosFinales.BlobStorage.v1;

/// <summary>
/// Controlador REST para reemplazar blobs
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
public class ReemplazarBlobControlador : ControllerBase
{
    private readonly IReemplazarBlobCasoDeUso _reemplazarBlob;

    public ReemplazarBlobControlador(IReemplazarBlobCasoDeUso reemplazarBlob)
    {
        _reemplazarBlob = reemplazarBlob ?? throw new ArgumentNullException(nameof(reemplazarBlob));
    }

    /// <summary>
    /// Reemplaza el contenido de un blob existente
    /// </summary>
    [HttpPut("{contenedor}/{nombreBlob}")]
    [ProducesResponseType(typeof(BlobDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReemplazarBlob(
        [FromRoute] string contenedor,
        [FromRoute] string nombreBlob,
        [FromBody] ReemplazarBlobDto dto,
        CancellationToken cancellationToken)
    {
        // Asegurar que los parámetros de ruta coinciden con el DTO
        dto.Contenedor = contenedor;
        dto.NombreBlob = nombreBlob;

        var resultado = await _reemplazarBlob.EjecutarAsync(dto, cancellationToken);

        if (!resultado.EsExitoso)
        {
            if (resultado.Error?.Contains("no existe") == true)
            {
                return NotFound(new { error = resultado.Error });
            }
            return BadRequest(new { error = resultado.Error });
        }

        return Ok(resultado.Valor);
    }
}
