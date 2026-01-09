using Microsoft.AspNetCore.Mvc;
using Contratos = SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using Puertos = SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Api.PuntosFinales.Catalogo.v1;

/// <summary>
/// Gestión de catálogos
/// </summary>
[ApiController]
[Route("api/catalogos/v1")]
public class CatalogoControlador : ControllerBase
{
    private readonly Puertos.IObtenerCatalogoCasoDeUso _obtenerCasoDeUso;
    private readonly Puertos.IObtenerTodosCatalogosCasoDeUso _obtenerTodosCasoDeUso;
    private readonly Puertos.ICrearCatalogoCasoDeUso _crearCasoDeUso;
    private readonly Puertos.IActualizarCatalogoCasoDeUso _actualizarCasoDeUso;
    private readonly Puertos.IEliminarCatalogoCasoDeUso _eliminarCasoDeUso;
    private readonly Puertos.IObtenerCatalogoDetallesCasoDeUso _obtenerCatalogoDetallesCasoDeUso;
    private readonly ILogger<CatalogoControlador> _logger;

    public CatalogoControlador(
        Puertos.IObtenerCatalogoCasoDeUso obtenerCasoDeUso,
        Puertos.IObtenerTodosCatalogosCasoDeUso obtenerTodosCasoDeUso,
        Puertos.ICrearCatalogoCasoDeUso crearCasoDeUso,
        Puertos.IActualizarCatalogoCasoDeUso actualizarCasoDeUso,
        Puertos.IEliminarCatalogoCasoDeUso eliminarCasoDeUso,
        Puertos.IObtenerCatalogoDetallesCasoDeUso obtenerCatalogoDetallesCasoDeUso,
        ILogger<CatalogoControlador> logger)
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
    /// Obtiene todos los catálogos activos de una compañía
    /// </summary>
    [HttpGet("compania")]
    [ProducesResponseType(typeof(Resultado<List<Contratos.CatalogoDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<List<Contratos.CatalogoDto>>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerTodos([FromQuery] Guid idCompania)
    {
        _logger.LogInformation("Obteniendo todos los catálogos activos para compañía: {IdCompania}", idCompania);

        var resultado = await _obtenerTodosCasoDeUso.EjecutarAsync(idCompania);

        if (!resultado.Exitoso)
        {
            return StatusCode(resultado.CodigoHttp, Resultado<List<Contratos.CatalogoDto>>.Fallo(resultado.MensajeError ?? "Error"));
        }

        return Ok(Resultado<List<Contratos.CatalogoDto>>.Exito(resultado.Catalogos));
    }

    /// <summary>
    /// Obtiene un catálogo por ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(Resultado<Contratos.CatalogoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<Contratos.CatalogoDto>), StatusCodes.Status404NotFound)]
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
    /// Obtiene un catálogo con todos sus detalles por código
    /// </summary>
    [HttpGet("codigo/{codigo}/detalles")]
    [ProducesResponseType(typeof(Resultado<Contratos.CatalogoCompletoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<Contratos.CatalogoCompletoDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerCatalogoDetalles([FromRoute] string codigo, [FromQuery] Guid idCompania)
    {
        _logger.LogInformation("Obteniendo catálogo con detalles: {Codigo}, IdCompania: {IdCompania}", codigo, idCompania);
        
        var resultado = await _obtenerCatalogoDetallesCasoDeUso.EjecutarAsync(codigo, idCompania);

        if (!resultado.EsExitoso)
        {
            return NotFound(resultado);
        }

        return Ok(resultado);
    }

    /// <summary>
    /// Crea un nuevo catálogo
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(Resultado<Contratos.CatalogoDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Resultado<Contratos.CatalogoDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crear([FromBody] Contratos.CrearCatalogoDto dto)
    {
        var usuarioAuditoria = User?.Identity?.Name ?? "Sistema";
        
        var resultado = await _crearCasoDeUso.EjecutarAsync(dto, usuarioAuditoria);

        if (!resultado.EsExitoso)
        {
            return BadRequest(resultado);
        }

        return CreatedAtAction(
            nameof(ObtenerPorId),
            new { id = resultado.Valor!.IdCatalogos },
            resultado);
    }

    /// <summary>
    /// Actualiza un catálogo existente
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(Resultado<Contratos.CatalogoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<Contratos.CatalogoDto>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Resultado<Contratos.CatalogoDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Actualizar([FromRoute] Guid id, [FromBody] Contratos.ActualizarCatalogoDto dto)
    {
        if (id != dto.IdCatalogos)
        {
            return BadRequest(Resultado<Contratos.CatalogoDto>.Fallo("El ID de la ruta no coincide con el ID del cuerpo"));
        }

        var usuarioAuditoria = User?.Identity?.Name ?? "Sistema";
        var resultado = await _actualizarCasoDeUso.EjecutarAsync(dto, usuarioAuditoria);

        if (!resultado.EsExitoso)
        {
            return NotFound(resultado);
        }

        return Ok(resultado);
    }

    /// <summary>
    /// Elimina (lógicamente) un catálogo
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(typeof(Resultado<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<bool>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(Guid id)
    {
        var usuarioAuditoria = User?.Identity?.Name ?? "Sistema";
        var resultado = await _eliminarCasoDeUso.EjecutarAsync(id, usuarioAuditoria);

        if (!resultado.EsExitoso)
        {
            return NotFound(resultado);
        }

        return Ok(resultado);
    }
}

