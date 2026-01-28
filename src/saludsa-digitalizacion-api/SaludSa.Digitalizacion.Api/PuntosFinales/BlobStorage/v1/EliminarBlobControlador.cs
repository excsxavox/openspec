using Microsoft.AspNetCore.Mvc;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;

namespace SaludSa.Digitalizacion.Api.PuntosFinales.BlobStorage.v1;

/// <summary>
/// Controlador REST para eliminar blobs
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
public class EliminarBlobControlador : ControllerBase
{
    private readonly IEliminarBlobCasoDeUso _eliminarBlob;

    public EliminarBlobControlador(IEliminarBlobCasoDeUso eliminarBlob)
    {
        _eliminarBlob = eliminarBlob ?? throw new ArgumentNullException(nameof(eliminarBlob));
    }

    /// <summary>
    /// Elimina un blob
    /// </summary>
    [HttpDelete("{contenedor}/{nombreBlob}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EliminarBlob(
        [FromRoute] string contenedor,
        [FromRoute] string nombreBlob,
        [FromQuery] string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        var dto = new EliminarBlobDto
        {
            Contenedor = contenedor,
            NombreBlob = nombreBlob,
            NombreConexion = nombreConexion
        };

        var resultado = await _eliminarBlob.EjecutarAsync(dto, cancellationToken);

        if (!resultado.EsExitoso)
        {
            return NotFound(new { error = resultado.Error });
        }

        return NoContent();
    }
}
