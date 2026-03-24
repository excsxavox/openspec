using Microsoft.AspNetCore.Mvc;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;

namespace SaludSa.Digitalizacion.Api.PuntosFinales.BlobStorage.v1;

/// <summary>
/// Endpoint REST para mover archivos entre carpetas de la estructura de digitalización (DESTINO, ELIMINADOS, ACTUALIZADOS).
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
public class MoverBlobDigitalizacionControlador : ControllerBase
{
    private readonly IMoverBlobDigitalizacionCasoDeUso _moverBlobDigitalizacion;

    /// <summary>
    /// Inicializa el controlador.
    /// </summary>
    public MoverBlobDigitalizacionControlador(IMoverBlobDigitalizacionCasoDeUso moverBlobDigitalizacion)
    {
        _moverBlobDigitalizacion = moverBlobDigitalizacion ?? throw new ArgumentNullException(nameof(moverBlobDigitalizacion));
    }

    /// <summary>
    /// Mueve un blob desde la carpeta origen a la carpeta destino bajo la misma raíz de sponsor.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(MoverBlobDigitalizacionResultadoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> MoverBlobDigitalizacion(
        [FromBody] MoverBlobDigitalizacionDto dto,
        CancellationToken cancellationToken)
    {
        var resultado = await _moverBlobDigitalizacion.EjecutarAsync(dto, cancellationToken);

        if (resultado.EsExitoso)
        {
            return Ok(resultado.Valor);
        }

        return resultado.CategoriaFallo switch
        {
            MoverBlobDigitalizacionFalloCategoria.Validacion =>
                BadRequest(new { error = resultado.Mensaje }),
            MoverBlobDigitalizacionFalloCategoria.OrigenNoExiste =>
                NotFound(new { error = resultado.Mensaje }),
            MoverBlobDigitalizacionFalloCategoria.DestinoExiste =>
                Conflict(new { error = resultado.Mensaje }),
            MoverBlobDigitalizacionFalloCategoria.ErrorInterno =>
                StatusCode(StatusCodes.Status500InternalServerError, new { error = resultado.Mensaje }),
            _ => StatusCode(StatusCodes.Status500InternalServerError, new { error = resultado.Mensaje })
        };
    }
}
