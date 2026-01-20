using Microsoft.AspNetCore.Mvc;
using SaludSa.BlobStorage.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.BlobStorage.Nucleo.BlobStorage.Aplicacion.Puertos;

namespace SaludSa.BlobStorage.Api.PuntosFinales.BlobStorage.v1;

/// <summary>
/// Controlador REST para crear blobs
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
public class CrearBlobControlador : ControllerBase
{
    private readonly ICrearBlobCasoDeUso _crearBlob;
    private readonly IObtenerBlobCasoDeUso _obtenerBlob;

    public CrearBlobControlador(
        ICrearBlobCasoDeUso crearBlob,
        IObtenerBlobCasoDeUso obtenerBlob)
    {
        _crearBlob = crearBlob ?? throw new ArgumentNullException(nameof(crearBlob));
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
            nameof(ObtenerBlobControlador.ObtenerBlob),
            controller: "ObtenerBlob",
            routeValues: new { contenedor = dto.Contenedor, nombreBlob = dto.NombreBlob, nombreConexion = dto.NombreConexion },
            value: resultado.Valor);
    }
}
