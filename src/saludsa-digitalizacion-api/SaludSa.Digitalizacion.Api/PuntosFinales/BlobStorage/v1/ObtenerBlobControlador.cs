using Microsoft.AspNetCore.Mvc;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;

namespace SaludSa.Digitalizacion.Api.PuntosFinales.BlobStorage.v1;

/// <summary>
/// Controlador REST para obtener y descargar blobs
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
public class ObtenerBlobControlador : ControllerBase
{
    private readonly IObtenerBlobCasoDeUso _obtenerBlob;

    public ObtenerBlobControlador(IObtenerBlobCasoDeUso obtenerBlob)
    {
        _obtenerBlob = obtenerBlob ?? throw new ArgumentNullException(nameof(obtenerBlob));
    }

    /// <summary>
    /// Obtiene un blob existente
    /// </summary>
    [HttpGet("{contenedor}/{nombreBlob}")]
    [ProducesResponseType(typeof(ObtenerBlobDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerBlob(
        [FromRoute] string contenedor,
        [FromRoute] string nombreBlob,
        [FromQuery] string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        var resultado = await _obtenerBlob.EjecutarAsync(contenedor, nombreBlob, nombreConexion, cancellationToken);

        if (!resultado.EsExitoso)
        {
            return NotFound(new { error = resultado.Error });
        }

        return Ok(resultado.Valor);
    }

    /// <summary>
    /// Descarga el contenido de un blob como archivo
    /// </summary>
    [HttpGet("{contenedor}/{nombreBlob}/descargar")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DescargarBlob(
        [FromRoute] string contenedor,
        [FromRoute] string nombreBlob,
        [FromQuery] string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        var resultado = await _obtenerBlob.EjecutarAsync(contenedor, nombreBlob, nombreConexion, cancellationToken);

        if (!resultado.EsExitoso)
        {
            return NotFound(new { error = resultado.Error });
        }

        var blob = resultado.Valor!;
        return File(
            blob.Contenido,
            blob.Informacion.TipoContenido,
            blob.NombreBlob);
    }
}
