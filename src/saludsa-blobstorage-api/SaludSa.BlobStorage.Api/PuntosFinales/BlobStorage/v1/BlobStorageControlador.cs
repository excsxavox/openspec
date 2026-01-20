using Microsoft.AspNetCore.Mvc;
using SaludSa.BlobStorage.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.BlobStorage.Nucleo.BlobStorage.Aplicacion.Puertos;

namespace SaludSa.BlobStorage.Api.PuntosFinales.BlobStorage.v1;

/// <summary>
/// Controlador REST para operaciones de Blob Storage
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
public class BlobStorageControlador : ControllerBase
{
    private readonly ICrearBlobCasoDeUso _crearBlob;
    private readonly IEliminarBlobCasoDeUso _eliminarBlob;
    private readonly IReemplazarBlobCasoDeUso _reemplazarBlob;
    private readonly IObtenerBlobCasoDeUso _obtenerBlob;

    public BlobStorageControlador(
        ICrearBlobCasoDeUso crearBlob,
        IEliminarBlobCasoDeUso eliminarBlob,
        IReemplazarBlobCasoDeUso reemplazarBlob,
        IObtenerBlobCasoDeUso obtenerBlob)
    {
        _crearBlob = crearBlob ?? throw new ArgumentNullException(nameof(crearBlob));
        _eliminarBlob = eliminarBlob ?? throw new ArgumentNullException(nameof(eliminarBlob));
        _reemplazarBlob = reemplazarBlob ?? throw new ArgumentNullException(nameof(reemplazarBlob));
        _obtenerBlob = obtenerBlob ?? throw new ArgumentNullException(nameof(obtenerBlob));
    }

    /// <summary>
    /// Crea un nuevo blob
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(BlobDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CrearBlob([FromBody] CrearBlobDto dto, CancellationToken cancellationToken)
    {
        var resultado = await _crearBlob.EjecutarAsync(dto, cancellationToken);

        if (!resultado.EsExitoso)
        {
            return BadRequest(new { error = resultado.Error });
        }

        return CreatedAtAction(
            nameof(ObtenerBlob),
            new { contenedor = dto.Contenedor, nombreBlob = dto.NombreBlob },
            resultado.Valor);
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
