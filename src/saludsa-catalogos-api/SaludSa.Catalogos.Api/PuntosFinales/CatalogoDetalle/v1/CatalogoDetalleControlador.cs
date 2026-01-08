using Microsoft.AspNetCore.Mvc;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Catalogos.Api.PuntosFinales.CatalogoDetalle.v1;

[ApiController]
[Route("api/catalogos/v1")]
public class CatalogoDetalleControlador : ControllerBase
{
    private readonly ICrearCatalogoDetalleCasoDeUso _crearCasoDeUso;
    private readonly IObtenerDetallesPorMaestroCasoDeUso _obtenerPorMaestroCasoDeUso;
    private readonly IObtenerDetallesPorNivelCasoDeUso _obtenerPorNivelCasoDeUso;
    private readonly ILogger<CatalogoDetalleControlador> _logger;

    public CatalogoDetalleControlador(
        ICrearCatalogoDetalleCasoDeUso crearCasoDeUso,
        IObtenerDetallesPorMaestroCasoDeUso obtenerPorMaestroCasoDeUso,
        IObtenerDetallesPorNivelCasoDeUso obtenerPorNivelCasoDeUso,
        ILogger<CatalogoDetalleControlador> logger)
    {
        _crearCasoDeUso = crearCasoDeUso;
        _obtenerPorMaestroCasoDeUso = obtenerPorMaestroCasoDeUso;
        _obtenerPorNivelCasoDeUso = obtenerPorNivelCasoDeUso;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene todos los detalles de un catálogo maestro
    /// </summary>
    [HttpGet("detalles-maestro")]
    [ProducesResponseType(typeof(Resultado<List<CatalogoDetalleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerPorMaestro([FromQuery] Guid idCatalogoMaestro)
    {
        _logger.LogInformation("Obteniendo detalles para catálogo maestro: {IdMaestro}", idCatalogoMaestro);

        var resultado = await _obtenerPorMaestroCasoDeUso.EjecutarAsync(idCatalogoMaestro);

        if (!resultado.EsExitoso)
        {
            return BadRequest(resultado);
        }

        return Ok(resultado);
    }

    /// <summary>
    /// Obtiene detalles por nivel de un catálogo maestro
    /// </summary>
    [HttpGet("detalles-maestro-nivel")]
    [ProducesResponseType(typeof(Resultado<List<CatalogoDetalleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerPorNivel([FromQuery] Guid idCatalogoMaestro, [FromQuery] int nivel)
    {
        _logger.LogInformation("Obteniendo detalles nivel {Nivel} para catálogo maestro: {IdMaestro}", 
            nivel, idCatalogoMaestro);

        var resultado = await _obtenerPorNivelCasoDeUso.EjecutarAsync(idCatalogoMaestro, nivel);

        if (!resultado.EsExitoso)
        {
            return BadRequest(resultado);
        }

        return Ok(resultado);
    }

    /// <summary>
    /// Crea un nuevo catálogo detalle
    /// </summary>
    [HttpPost("detalles")]
    [ProducesResponseType(typeof(Resultado<CatalogoDetalleDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Resultado<CatalogoDetalleDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crear([FromBody] CrearCatalogoDetalleDto dto)
    {
        var resultado = await _crearCasoDeUso.EjecutarAsync(dto);

        if (!resultado.EsExitoso)
        {
            return BadRequest(resultado);
        }

        return CreatedAtAction(
            nameof(ObtenerPorMaestro),
            new { idCatalogoMaestro = resultado.Valor!.IdCatalogoMaestro },
            resultado);
    }
}

