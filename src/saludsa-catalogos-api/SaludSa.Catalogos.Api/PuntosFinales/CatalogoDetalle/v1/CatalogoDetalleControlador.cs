using Microsoft.AspNetCore.Mvc;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;

namespace SaludSa.Catalogos.Api.PuntosFinales.CatalogoDetalle.v1;

[ApiController]
[Route("api/catalogos/v1")]
public class CatalogoDetalleControlador : ControllerBase
{
    private readonly ICrearCatalogoDetalleCasoDeUso _crearCasoDeUso;
    private readonly IObtenerDetallesPorMaestroCasoDeUso _obtenerPorMaestroCasoDeUso;
    private readonly IObtenerDetallesPorNivelCasoDeUso _obtenerPorNivelCasoDeUso;
    private readonly IObtenerDetallesPorCodigoMaestroCasoDeUso _obtenerPorCodigoMaestroCasoDeUso;
    private readonly ILoggerPort _loggerEventGrid;

    // Constantes para claves de logging repetidas (S1192)
    private static class ClavesLogging
    {
        public const string ClaveIdMaestro = "IdMaestro";
        public const string ClaveCodigo = "Codigo";
    }

    public CatalogoDetalleControlador(
        ICrearCatalogoDetalleCasoDeUso crearCasoDeUso,
        IObtenerDetallesPorMaestroCasoDeUso obtenerPorMaestroCasoDeUso,
        IObtenerDetallesPorNivelCasoDeUso obtenerPorNivelCasoDeUso,
        IObtenerDetallesPorCodigoMaestroCasoDeUso obtenerPorCodigoMaestroCasoDeUso,
        ILoggerPort loggerEventGrid)
    {
        _crearCasoDeUso = crearCasoDeUso;
        _obtenerPorMaestroCasoDeUso = obtenerPorMaestroCasoDeUso;
        _obtenerPorNivelCasoDeUso = obtenerPorNivelCasoDeUso;
        _obtenerPorCodigoMaestroCasoDeUso = obtenerPorCodigoMaestroCasoDeUso;
        _loggerEventGrid = loggerEventGrid;
    }

    /// <summary>
    /// Obtiene los detalles activos de un catálogo maestro por su código (ej: TIPO_REPORTE_DETALLE_PAGOS).
    /// Para catálogos globales no enviar idCompania; para catálogos por compañía, enviar el Guid.
    /// </summary>
    [HttpGet("detalles-por-codigo-maestro")]
    [ProducesResponseType(typeof(RespuestaApi<List<CatalogoDetalleDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerPorCodigoMaestro(
        [FromQuery] string codigo,
        [FromQuery] Guid? idCompania = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerDetallesPorCodigoMaestroRequest(codigo, idCompania);
            var resultado = await _obtenerPorCodigoMaestroCasoDeUso.EjecutarAsync(request, cancellationToken);

            if (!resultado.EsExitoso)
            {
                return resultado.Error?.Contains("No se encontró") == true
                    ? this.NotFound(resultado.Error, resultado.Errores)
                    : this.BadRequest(resultado.Error ?? "Error al obtener detalles", resultado.Errores);
            }

            return this.Ok(resultado.Valor!, "Detalles obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener detalles del catálogo por código", ex, new Dictionary<string, string>
            {
                { ClavesLogging.ClaveCodigo, codigo ?? string.Empty }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener los detalles del catálogo");
        }
    }

    /// <summary>
    /// Obtiene todos los detalles de un catálogo maestro
    /// </summary>
    [HttpGet("detalles-maestro")]
    [ProducesResponseType(typeof(RespuestaApi<List<CatalogoDetalleDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerPorMaestro(
        [FromQuery] Guid idCatalogoMaestro,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var resultado = await _obtenerPorMaestroCasoDeUso.EjecutarAsync(idCatalogoMaestro, cancellationToken);

            if (!resultado.EsExitoso)
            {
                return this.BadRequest(resultado.Error ?? "Error al obtener detalles", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Detalles obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener detalles del catálogo maestro", ex, new Dictionary<string, string>
            {
                { ClavesLogging.ClaveIdMaestro, idCatalogoMaestro.ToString() }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener los detalles del catálogo");
        }
    }

    /// <summary>
    /// Obtiene detalles por nivel de un catálogo maestro
    /// </summary>
    [HttpGet("detalles-maestro-nivel")]
    [ProducesResponseType(typeof(RespuestaApi<List<CatalogoDetalleDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerPorNivel(
        [FromQuery] Guid idCatalogoMaestro, 
        [FromQuery] Guid? idCatalogoDetallePadre = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var resultado = await _obtenerPorNivelCasoDeUso.EjecutarAsync(idCatalogoMaestro, idCatalogoDetallePadre, cancellationToken);

            if (!resultado.EsExitoso)
            {
                return this.BadRequest(resultado.Error ?? "Error al obtener detalles", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Detalles obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener detalles por nivel del catálogo maestro", ex, new Dictionary<string, string>
            {
                { ClavesLogging.ClaveIdMaestro, idCatalogoMaestro.ToString() }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener los detalles del catálogo");
        }
    }

    /// <summary>
    /// Crea un nuevo catálogo detalle
    /// </summary>
    [HttpPost("detalles")]
    [ProducesResponseType(typeof(RespuestaApi<CatalogoDetalleDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Crear(
        [FromBody] CrearCatalogoDetalleDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener usuario de auditoría del token o usar "Sistema" por defecto
            var usuarioAuditoria = User.Identity?.Name ?? "Sistema";

            var resultado = await _crearCasoDeUso.EjecutarAsync(dto, usuarioAuditoria, cancellationToken);

            if (!resultado.EsExitoso)
            {
                return this.BadRequest(resultado.Error ?? "Error al crear catálogo detalle", resultado.Errores);
            }

            return this.Created(resultado.Valor!, "Catálogo detalle creado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear catálogo detalle", ex, new Dictionary<string, string>
            {
                { ClavesLogging.ClaveCodigo, dto.Codigo }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al crear el catálogo detalle");
        }
    }
}

