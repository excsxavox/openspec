using Microsoft.AspNetCore.Mvc;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;

namespace SaludSa.Digitalizacion.Api.PuntosFinales.BlobStorage.v1;

/// <summary>
/// Controlador REST para crear blobs
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
public class CrearBlobControlador : ControllerBase
{
    private readonly ICrearBlobCasoDeUso _crearBlob;

    public CrearBlobControlador(ICrearBlobCasoDeUso crearBlob)
    {
        _crearBlob = crearBlob ?? throw new ArgumentNullException(nameof(crearBlob));
    }

    /// <summary>
    /// Crea un nuevo blob en el contenedor especificado.
    /// Si se proporciona nombreConexion, se buscará el secreto en Key Vault con ese nombre exacto.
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
            "ObtenerBlob",
            new { contenedor = dto.Contenedor, nombreBlob = dto.NombreBlob, nombreConexion = dto.NombreConexion },
            resultado.Valor);
    }
}
