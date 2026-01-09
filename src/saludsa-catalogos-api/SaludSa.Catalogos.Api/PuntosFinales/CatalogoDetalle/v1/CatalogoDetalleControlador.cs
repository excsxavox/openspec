using Microsoft.AspNetCore.Mvc;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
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
    [ProducesResponseType(typeof(RespuestaApi<List<CatalogoDetalleDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerPorMaestro(
        [FromQuery] Guid idCatalogoMaestro,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Obteniendo detalles para catálogo maestro: {IdMaestro}", idCatalogoMaestro);

            var resultado = await _obtenerPorMaestroCasoDeUso.EjecutarAsync(idCatalogoMaestro, cancellationToken);

            if (!resultado.EsExitoso)
            {
                return this.BadRequest(resultado.Error ?? "Error al obtener detalles", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Detalles obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener detalles del catálogo maestro: {IdMaestro}", idCatalogoMaestro);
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
            _logger.LogInformation("Obteniendo detalles para catálogo maestro: {IdMaestro}, padre: {IdPadre}", 
                idCatalogoMaestro, idCatalogoDetallePadre?.ToString() ?? "raíz");

            var resultado = await _obtenerPorNivelCasoDeUso.EjecutarAsync(idCatalogoMaestro, idCatalogoDetallePadre, cancellationToken);

            if (!resultado.EsExitoso)
            {
                return this.BadRequest(resultado.Error ?? "Error al obtener detalles", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Detalles obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener detalles por nivel del catálogo maestro: {IdMaestro}", idCatalogoMaestro);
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

            _logger.LogInformation("Creando catálogo detalle con código: {Codigo} para catálogo: {IdCatalogos}", 
                dto.Codigo, dto.IdCatalogos);

            var resultado = await _crearCasoDeUso.EjecutarAsync(dto, usuarioAuditoria, cancellationToken);

            if (!resultado.EsExitoso)
            {
                return this.BadRequest(resultado.Error ?? "Error al crear catálogo detalle", resultado.Errores);
            }

            return this.Created(resultado.Valor!, "Catálogo detalle creado exitosamente");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear catálogo detalle: {Codigo}", dto.Codigo);
            return this.ErrorDesdeExcepcion(ex, "Error al crear el catálogo detalle");
        }
    }
}

