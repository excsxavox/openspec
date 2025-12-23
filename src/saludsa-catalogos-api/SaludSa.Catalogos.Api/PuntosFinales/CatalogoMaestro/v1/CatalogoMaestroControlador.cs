using Microsoft.AspNetCore.Mvc;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Api.PuntosFinales.CatalogoMaestro.v1;

/// <summary>
/// Gestión de catálogos maestros
/// </summary>
[ApiController]
[Route("api/catalogos/v1")]
public class CatalogoMaestroControlador : ControllerBase
{
    private readonly ObtenerCatalogoMaestroCasoDeUso _obtenerCasoDeUso;
    private readonly IObtenerTodosCatalogosMaestrosCasoDeUso _obtenerTodosCasoDeUso;
    private readonly CrearCatalogoMaestroCasoDeUso _crearCasoDeUso;
    private readonly ActualizarCatalogoMaestroCasoDeUso _actualizarCasoDeUso;
    private readonly EliminarCatalogoMaestroCasoDeUso _eliminarCasoDeUso;
    private readonly ObtenerCatalogoDetallesCasoDeUso _obtenerCatalogoDetallesCasoDeUso;
    private readonly ILogger<CatalogoMaestroControlador> _logger;

    public CatalogoMaestroControlador(
        ObtenerCatalogoMaestroCasoDeUso obtenerCasoDeUso,
        IObtenerTodosCatalogosMaestrosCasoDeUso obtenerTodosCasoDeUso,
        CrearCatalogoMaestroCasoDeUso crearCasoDeUso,
        ActualizarCatalogoMaestroCasoDeUso actualizarCasoDeUso,
        EliminarCatalogoMaestroCasoDeUso eliminarCasoDeUso,
        ObtenerCatalogoDetallesCasoDeUso obtenerCatalogoDetallesCasoDeUso,
        ILogger<CatalogoMaestroControlador> logger)
    {
        _obtenerCasoDeUso = obtenerCasoDeUso;
        _obtenerTodosCasoDeUso = obtenerTodosCasoDeUso;
        _crearCasoDeUso = crearCasoDeUso;
        _actualizarCasoDeUso = actualizarCasoDeUso;
        _eliminarCasoDeUso = eliminarCasoDeUso;
        _obtenerCatalogoDetallesCasoDeUso = obtenerCatalogoDetallesCasoDeUso;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene todos los catálogos maestros de una empresa
    /// </summary>
    [HttpGet("maestros-empresa/{idEmpresa}")]
    [ProducesResponseType(typeof(Resultado<List<CatalogoMaestroDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<List<CatalogoMaestroDto>>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerTodos(Guid idEmpresa)
    {
        _logger.LogInformation("Obteniendo todos los catálogos maestros para empresa: {IdEmpresa}", idEmpresa);

        var resultado = await _obtenerTodosCasoDeUso.EjecutarAsync(idEmpresa);

        if (!resultado.Exitoso)
        {
            return StatusCode(resultado.CodigoHttp, Resultado<List<CatalogoMaestroDto>>.Fallo(resultado.MensajeError ?? "Error"));
        }

        return Ok(Resultado<List<CatalogoMaestroDto>>.Exito(resultado.Catalogos));
    }

    /// <summary>
    /// Obtiene un catálogo maestro por ID
    /// </summary>
    [HttpGet("maestros/{id}")]
    [ProducesResponseType(typeof(Resultado<CatalogoMaestroDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<CatalogoMaestroDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPorId(Guid id)
    {
        var resultado = await _obtenerCasoDeUso.EjecutarAsync(id);

        if (!resultado.EsExitoso)
        {
            return NotFound(resultado);
        }

        return Ok(resultado);
    }

    /// <summary>
    /// Obtiene un catálogo maestro con todos sus detalles por código
    /// </summary>
    [HttpGet("maestro-detalles/{codigo}")]
    [ProducesResponseType(typeof(Resultado<CatalogoCompletoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<CatalogoCompletoDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerCatalogoDetalles(string codigo, [FromQuery] Guid? idEmpresa = null)
    {
        _logger.LogInformation("Obteniendo catálogo con detalles: {Codigo}, IdEmpresa: {IdEmpresa}", codigo, idEmpresa);
        
        var resultado = await _obtenerCatalogoDetallesCasoDeUso.EjecutarAsync(codigo, idEmpresa);

        if (!resultado.EsExitoso)
        {
            return NotFound(resultado);
        }

        return Ok(resultado);
    }

    /// <summary>
    /// Crea un nuevo catálogo maestro
    /// </summary>
    [HttpPost("maestros")]
    [ProducesResponseType(typeof(Resultado<CatalogoMaestroDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Resultado<CatalogoMaestroDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crear([FromBody] CrearCatalogoMaestroDto dto)
    {
        var resultado = await _crearCasoDeUso.EjecutarAsync(dto);

        if (!resultado.EsExitoso)
        {
            return BadRequest(resultado);
        }

        return CreatedAtAction(
            nameof(ObtenerPorId),
            new { id = resultado.Valor!.IdCatalogoMaestro },
            resultado);
    }

    /// <summary>
    /// Actualiza un catálogo maestro existente
    /// </summary>
    [HttpPut("maestros/{id}")]
    [ProducesResponseType(typeof(Resultado<CatalogoMaestroDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<CatalogoMaestroDto>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Resultado<CatalogoMaestroDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Actualizar(Guid id, [FromBody] ActualizarCatalogoMaestroDto dto)
    {
        if (id != dto.IdCatalogoMaestro)
        {
            return BadRequest(Resultado<CatalogoMaestroDto>.Fallo("El ID de la URL no coincide con el ID del cuerpo"));
        }

        var resultado = await _actualizarCasoDeUso.EjecutarAsync(dto);

        if (!resultado.EsExitoso)
        {
            return NotFound(resultado);
        }

        return Ok(resultado);
    }

    /// <summary>
    /// Elimina (lógicamente) un catálogo maestro
    /// </summary>
    [HttpDelete("maestros/{id}")]
    [ProducesResponseType(typeof(Resultado<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<bool>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(Guid id)
    {
        var resultado = await _eliminarCasoDeUso.EjecutarAsync(id);

        if (!resultado.EsExitoso)
        {
            return NotFound(resultado);
        }

        return Ok(resultado);
    }
}

