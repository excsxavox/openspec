using Microsoft.AspNetCore.Mvc;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Compartido.Dominio.Resultados;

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
    /// Obtiene todos los detalles activos de un catálogo
    /// </summary>
    [HttpGet("detalles/{idCatalogos}")]
    [ProducesResponseType(typeof(Resultado<List<CatalogoDetalleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerPorCatalogo([FromRoute] Guid idCatalogos)
    {
        _logger.LogInformation("Obteniendo detalles para catálogo: {IdCatalogos}", idCatalogos);

        var resultado = await _obtenerPorMaestroCasoDeUso.EjecutarAsync(idCatalogos);

        if (!resultado.EsExitoso)
        {
            return BadRequest(resultado);
        }

        return Ok(resultado);
    }

    /// <summary>
    /// Obtiene detalles hijos de un detalle padre (jerarquía)
    /// </summary>
    [HttpGet("detalles/{idCatalogos}/hijos")]
    [ProducesResponseType(typeof(Resultado<List<CatalogoDetalleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerPorPadre(
        [FromRoute] Guid idCatalogos, 
        [FromQuery] Guid? idCatalogoDetallePadre = null)
    {
        _logger.LogInformation("Obteniendo detalles hijos para catálogo: {IdCatalogos}, padre: {IdPadre}", 
            idCatalogos, idCatalogoDetallePadre?.ToString() ?? "raíz");

        var resultado = await _obtenerPorNivelCasoDeUso.EjecutarAsync(idCatalogos, idCatalogoDetallePadre);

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
        var usuarioAuditoria = User?.Identity?.Name ?? "Sistema";
        var resultado = await _crearCasoDeUso.EjecutarAsync(dto, usuarioAuditoria);

        if (!resultado.EsExitoso)
        {
            return BadRequest(resultado);
        }

        return CreatedAtAction(
            nameof(ObtenerPorCatalogo),
            new { idCatalogos = resultado.Valor!.IdCatalogos },
            resultado);
    }
}

