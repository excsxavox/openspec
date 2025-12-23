using Microsoft.AspNetCore.Mvc;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Api.PuntosFinales.CatalogoDetalle.v1;

[ApiController]
[Route("api/catalogos/v1")]
public class CatalogoDetalleControlador : ControllerBase
{
    private readonly CrearCatalogoDetalleCasoDeUso _crearCasoDeUso;
    private readonly ICatalogoDetalleRepositorio _repository;
    private readonly ILogger<CatalogoDetalleControlador> _logger;

    public CatalogoDetalleControlador(
        CrearCatalogoDetalleCasoDeUso crearCasoDeUso,
        ICatalogoDetalleRepositorio repository,
        ILogger<CatalogoDetalleControlador> logger)
    {
        _crearCasoDeUso = crearCasoDeUso;
        _repository = repository;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene todos los detalles de un catálogo maestro
    /// </summary>
    [HttpGet("detalles-maestro/{idCatalogoMaestro}")]
    [ProducesResponseType(typeof(Resultado<List<CatalogoDetalleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerPorMaestro(Guid idCatalogoMaestro)
    {
        _logger.LogInformation("Obteniendo detalles para catálogo maestro: {IdMaestro}", idCatalogoMaestro);

        var detalles = await _repository.ObtenerActivosPorMaestroAsync(idCatalogoMaestro);

        var detallesDto = detalles.Select(d => new CatalogoDetalleDto
        {
            IdCatalogoDetalle = d.IdCatalogoDetalle,
            IdCatalogoMaestro = d.IdCatalogoMaestro,
            IdEmpresa = d.IdEmpresa,
            Nivel = d.Nivel,
            CodigoDetalle = d.CodigoDetalle,
            Valor = d.Valor,
            OrdenNivel = d.OrdenNivel,
            OrdenRelacion = d.OrdenRelacion,
            EstaActivo = d.EstaActivo,
            FechaCreacion = d.FechaCreacion,
            FechaActualizacion = d.FechaActualizacion
        }).ToList();

        return Ok(Resultado<List<CatalogoDetalleDto>>.Exito(detallesDto));
    }

    /// <summary>
    /// Obtiene detalles por nivel de un catálogo maestro
    /// </summary>
    [HttpGet("detalles-maestro-nivel/{idCatalogoMaestro}/{nivel}")]
    [ProducesResponseType(typeof(Resultado<List<CatalogoDetalleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerPorNivel(Guid idCatalogoMaestro, int nivel)
    {
        _logger.LogInformation("Obteniendo detalles nivel {Nivel} para catálogo maestro: {IdMaestro}", 
            nivel, idCatalogoMaestro);

        var detalles = await _repository.ObtenerPorNivelAsync(idCatalogoMaestro, nivel);

        var detallesDto = detalles.Select(d => new CatalogoDetalleDto
        {
            IdCatalogoDetalle = d.IdCatalogoDetalle,
            IdCatalogoMaestro = d.IdCatalogoMaestro,
            IdEmpresa = d.IdEmpresa,
            Nivel = d.Nivel,
            CodigoDetalle = d.CodigoDetalle,
            Valor = d.Valor,
            OrdenNivel = d.OrdenNivel,
            OrdenRelacion = d.OrdenRelacion,
            EstaActivo = d.EstaActivo,
            FechaCreacion = d.FechaCreacion,
            FechaActualizacion = d.FechaActualizacion
        }).ToList();

        return Ok(Resultado<List<CatalogoDetalleDto>>.Exito(detallesDto));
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

