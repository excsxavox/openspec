using Microsoft.AspNetCore.Mvc;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;

namespace SaludSa.Catalogos.Api.PuntosFinales.CatalogoMaestro.v1;

/// <summary>
/// Gestión de catálogos maestros
/// </summary>
[ApiController]
[Route("api/catalogos/v1")]
public class CatalogoMaestroControlador : ControllerBase
{
    private readonly IObtenerCatalogoCasoDeUso _obtenerCasoDeUso;
    private readonly IObtenerTodosCatalogosCasoDeUso _obtenerTodosCasoDeUso;
    private readonly ICrearCatalogoCasoDeUso _crearCasoDeUso;
    private readonly IActualizarCatalogoCasoDeUso _actualizarCasoDeUso;
    private readonly IEliminarCatalogoCasoDeUso _eliminarCasoDeUso;
    private readonly IObtenerCatalogoDetallesCasoDeUso _obtenerCatalogoDetallesCasoDeUso;
    private readonly ILoggerPort _loggerEventGrid;

    // Constantes para claves de logging repetidas (S1192)
    private static class ClavesLogging
    {
        public const string ClaveIdEmpresa = "IdEmpresa";
        public const string ClaveIdMaestro = "IdMaestro";
        public const string ClaveCodigo = "Codigo";
    }

    public CatalogoMaestroControlador(
        IObtenerCatalogoCasoDeUso obtenerCasoDeUso,
        IObtenerTodosCatalogosCasoDeUso obtenerTodosCasoDeUso,
        ICrearCatalogoCasoDeUso crearCasoDeUso,
        IActualizarCatalogoCasoDeUso actualizarCasoDeUso,
        IEliminarCatalogoCasoDeUso eliminarCasoDeUso,
        IObtenerCatalogoDetallesCasoDeUso obtenerCatalogoDetallesCasoDeUso,
        ILoggerPort loggerEventGrid)
    {
        _obtenerCasoDeUso = obtenerCasoDeUso;
        _obtenerTodosCasoDeUso = obtenerTodosCasoDeUso;
        _crearCasoDeUso = crearCasoDeUso;
        _actualizarCasoDeUso = actualizarCasoDeUso;
        _eliminarCasoDeUso = eliminarCasoDeUso;
        _obtenerCatalogoDetallesCasoDeUso = obtenerCatalogoDetallesCasoDeUso;
        _loggerEventGrid = loggerEventGrid;
    }

    /// <summary>
    /// Obtiene todos los catálogos maestros de una empresa
    /// </summary>
    [HttpGet("maestros-empresa")]
    [ProducesResponseType(typeof(RespuestaApi<List<CatalogoDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerTodos(
        [FromQuery] Guid idEmpresa,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var resultado = await _obtenerTodosCasoDeUso.EjecutarAsync((Guid?)idEmpresa, cancellationToken);

            if (!resultado.Exitoso)
            {
                var errores = string.IsNullOrEmpty(resultado.MensajeError) 
                    ? new List<string>() 
                    : new List<string> { resultado.MensajeError };

                return resultado.CodigoHttp switch
                {
                    400 => this.BadRequest(resultado.MensajeError ?? "Error al obtener catálogos maestros", errores),
                    _ => this.InternalServerError(resultado.MensajeError ?? "Error interno al obtener catálogos maestros", errores)
                };
            }

            return this.Ok(resultado.Catalogos ?? new List<CatalogoDto>(), "Catálogos maestros obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener catálogos maestros para empresa", ex, new Dictionary<string, string>
            {
                { ClavesLogging.ClaveIdEmpresa, idEmpresa.ToString() }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener los catálogos maestros");
        }
    }

    /// <summary>
    /// Obtiene un catálogo maestro por ID
    /// </summary>
    [HttpGet("maestros")]
    [ProducesResponseType(typeof(RespuestaApi<CatalogoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerPorId(
        [FromQuery] Guid idMaestro,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var resultado = await _obtenerCasoDeUso.EjecutarAsync(idMaestro, cancellationToken);

            if (!resultado.EsExitoso)
            {
                return this.NotFound(resultado.Error ?? "Catálogo maestro no encontrado", resultado.Errores);
            }

            return this.Ok(resultado.Valor!, "Catálogo maestro obtenido exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener catálogo maestro con ID", ex, new Dictionary<string, string>
            {
                { ClavesLogging.ClaveIdMaestro, idMaestro.ToString() }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener el catálogo maestro");
        }
    }

    /// <summary>
    /// Obtiene un catálogo maestro con todos sus detalles por código
    /// </summary>
    [HttpGet("maestro-detalles")]
    [ProducesResponseType(typeof(RespuestaApi<CatalogoCompletoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerCatalogoDetalles(
        [FromQuery] string codigo,
        [FromQuery] Guid? idEmpresa = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(codigo))
            {
                return this.BadRequest("El código del catálogo es requerido", "Parámetro 'codigo' inválido");
            }
            
            var resultado = await _obtenerCatalogoDetallesCasoDeUso.EjecutarAsync(codigo, idEmpresa, cancellationToken);

            if (!resultado.EsExitoso)
            {
                return this.NotFound(resultado.Error ?? "Catálogo no encontrado", resultado.Errores);
            }

            return this.Ok(resultado.Valor!, "Catálogo con detalles obtenido exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener catálogo con detalles", ex, new Dictionary<string, string>
            {
                { ClavesLogging.ClaveCodigo, codigo }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener el catálogo con detalles");
        }
    }

    /// <summary>
    /// Crea un nuevo catálogo maestro
    /// </summary>
    [HttpPost("maestros")]
    [ProducesResponseType(typeof(RespuestaApi<CatalogoDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Crear(
        [FromBody] CrearCatalogoDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var usuarioAuditoria = User.Identity?.Name ?? "Sistema";
            var resultado = await _crearCasoDeUso.EjecutarAsync(dto, usuarioAuditoria, cancellationToken);

            if (!resultado.EsExitoso)
            {
                return this.BadRequest(resultado.Error ?? "Error al crear catálogo maestro", resultado.Errores);
            }

            return this.Created(resultado.Valor!, "Catálogo maestro creado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear catálogo maestro con código", ex, new Dictionary<string, string>
            {
                { ClavesLogging.ClaveCodigo, dto.Codigo }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al crear el catálogo maestro");
        }
    }

    /// <summary>
    /// Actualiza un catálogo maestro existente
    /// </summary>
    [HttpPut("maestros")]
    [ProducesResponseType(typeof(RespuestaApi<CatalogoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Actualizar(
        [FromQuery] Guid idMaestro,
        [FromBody] ActualizarCatalogoDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (idMaestro != dto.IdCatalogos)
            {
                return this.BadRequest("El ID del query parameter no coincide con el ID del cuerpo", "Parámetros inconsistentes");
            }

            var usuarioAuditoria = User.Identity?.Name ?? "Sistema";
            var resultado = await _actualizarCasoDeUso.EjecutarAsync(dto, usuarioAuditoria, cancellationToken);

            if (!resultado.EsExitoso)
            {
                return this.NotFound(resultado.Error ?? "Catálogo maestro no encontrado", resultado.Errores);
            }

            return this.Ok(resultado.Valor!, "Catálogo maestro actualizado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar catálogo maestro con ID", ex, new Dictionary<string, string>
            {
                { ClavesLogging.ClaveIdMaestro, idMaestro.ToString() }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al actualizar el catálogo maestro");
        }
    }

    /// <summary>
    /// Elimina (lógicamente) un catálogo maestro
    /// </summary>
    [HttpDelete("maestros")]
    [ProducesResponseType(typeof(RespuestaApi<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Eliminar(
        [FromQuery] Guid idMaestro,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var usuarioAuditoria = User.Identity?.Name ?? "Sistema";
            var resultado = await _eliminarCasoDeUso.EjecutarAsync(idMaestro, usuarioAuditoria, cancellationToken);

            if (!resultado.EsExitoso)
            {
                return this.NotFound(resultado.Error ?? "Catálogo maestro no encontrado", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Catálogo maestro eliminado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al eliminar catálogo maestro con ID", ex, new Dictionary<string, string>
            {
                { ClavesLogging.ClaveIdMaestro, idMaestro.ToString() }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al eliminar el catálogo maestro");
        }
    }
}

