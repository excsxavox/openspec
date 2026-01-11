using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Api.PuntosFinales.Compania.v1;

/// <summary>
/// Controlador para gestión de compañías
/// </summary>
[ApiController]
[Route("api/companias/v1")]
[Produces("application/json")]
[Authorize]
public class CompaniaControlador : ControllerBase
{
    private readonly ObtenerCompaniasJerarquicasCasoDeUso _obtenerCompaniasJerarquicasCasoDeUso;
    private readonly ICompaniaNegocioRepositorio _companiaNegocioRepositorio;
    private readonly ILogger<CompaniaControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;

    public CompaniaControlador(
        ObtenerCompaniasJerarquicasCasoDeUso obtenerCompaniasJerarquicasCasoDeUso,
        ICompaniaNegocioRepositorio companiaNegocioRepositorio,
        ILogger<CompaniaControlador> logger,
        ILoggerPort loggerEventGrid)
    {
        _obtenerCompaniasJerarquicasCasoDeUso = obtenerCompaniasJerarquicasCasoDeUso;
        _companiaNegocioRepositorio = companiaNegocioRepositorio;
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
    }

    /// <summary>
    /// Obtiene todas las compañías de la jerarquía desde la compañía del usuario autenticado hacia abajo
    /// </summary>
    /// <remarks>
    /// Obtiene el IdTenant desde el token JWT (claim id_compania).
    /// Luego obtiene el IdCompania real desde CompaniaNegocio para construir la jerarquía.
    /// El token debe incluirse en el header: Authorization: Bearer {token}
    /// </remarks>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de todas las compañías de la jerarquía</returns>
    /// <response code="200">Lista de compañías obtenida exitosamente</response>
    /// <response code="401">Token inválido o no proporcionado</response>
    /// <response code="404">No se encontró la relación de negocio (tenant) o la compañía del usuario</response>
    [HttpGet("jerarquia")]
    [ProducesResponseType(typeof(RespuestaApi<List<CompaniaItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerJerarquia(CancellationToken cancellationToken)
    {
        try
        {
            // Extraer IdTenant del token (el claim id_compania ahora contiene IdTenant)
            var idTenant = User.ObtenerIdCompania();
            
            if (!idTenant.HasValue)
            {
                _logger.LogWarning("No se encontró IdTenant (id_compania) en el token del usuario");
                return this.BadRequest("Token inválido o no proporcionado", "No se encontró información de tenant en el token");
            }

            // Obtener CompaniaNegocio para extraer el IdCompania real
            var companiaNegocio = await _companiaNegocioRepositorio.ObtenerPorIdAsync(idTenant.Value, cancellationToken);
            
            if (companiaNegocio == null)
            {
                _logger.LogWarning("No se encontró CompaniaNegocio con IdTenant: {IdTenant}", idTenant.Value);
                return this.NotFound("Relación de negocio no encontrada", new List<string> { $"No se encontró la relación de negocio con IdTenant: {idTenant.Value}" });
            }

            if (!companiaNegocio.Activo)
            {
                _logger.LogWarning("La relación de negocio con IdTenant {IdTenant} no está activa", idTenant.Value);
                return this.BadRequest("Relación de negocio inactiva", "La relación de negocio del usuario no está activa");
            }

            // Obtener el IdCompania real desde CompaniaNegocio
            var idCompaniaReal = companiaNegocio.IdCompania;

            _logger.LogInformation("Obteniendo compañías de la jerarquía para IdCompania: {IdCompania} (desde IdTenant: {IdTenant})", idCompaniaReal, idTenant.Value);

            _loggerEventGrid.Info("Solicitud de compañías de la jerarquía", new Dictionary<string, string>
            {
                { "Accion", "ObtenerCompaniasJerarquia" },
                { "IdTenant", idTenant.Value.ToString() },
                { "IdCompania", idCompaniaReal.ToString() }
            });

            var resultado = await _obtenerCompaniasJerarquicasCasoDeUso.EjecutarAsync(idCompaniaReal, cancellationToken);

            _loggerEventGrid.Info("Compañías obtenidas exitosamente", new Dictionary<string, string>
            {
                { "TotalCompanias", resultado.Count.ToString() }
            });

            return this.Ok(resultado, "Compañías obtenidas exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Acceso no autorizado al obtener compañías");
            return this.BadRequest("Token inválido o no proporcionado", ex.Message);
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            _logger.LogWarning(ex, "Compañía no encontrada");
            return this.NotFound("Compañía no encontrada", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener compañías de la jerarquía");
            return this.ErrorDesdeExcepcion(ex, "Error al obtener las compañías de la jerarquía");
        }
    }

    /// <summary>
    /// Obtiene las relaciones de negocio activas filtradas por ID de código de rol con información de compañía
    /// </summary>
    /// <remarks>
    /// Retorna todas las relaciones de negocio activas asociadas a un rol específico (IdCodigoRol).
    /// Realiza un join con la tabla Compania para incluir información de la compañía asociada.
    /// El token debe incluirse en el header: Authorization: Bearer {token}
    /// </remarks>
    /// <param name="idCodigoRol">ID del código de rol para filtrar las relaciones de negocio</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de relaciones de negocio activas para el rol especificado con información de compañía</returns>
    /// <response code="200">Lista de relaciones de negocio obtenida exitosamente (puede estar vacía)</response>
    /// <response code="400">ID de código de rol inválido</response>
    /// <response code="401">Token inválido o no proporcionado</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpGet("negocios/por-rol/{idCodigoRol:guid}")]
    [ProducesResponseType(typeof(RespuestaApi<List<CompaniaNegocioConCompaniaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerNegociosPorRol(
        Guid idCodigoRol,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (idCodigoRol == Guid.Empty)
            {
                _logger.LogWarning("Se recibió un ID de código de rol vacío");
                return this.BadRequest("ID de código de rol inválido", "El ID de código de rol no puede estar vacío");
            }

            _logger.LogInformation("Obteniendo relaciones de negocio para el rol: {IdCodigoRol}", idCodigoRol);

            _loggerEventGrid.Info("Solicitud de relaciones de negocio por rol", new Dictionary<string, string>
            {
                { "Accion", "ObtenerNegociosPorRol" },
                { "IdCodigoRol", idCodigoRol.ToString() }
            });

            var negociosConCompania = await _companiaNegocioRepositorio.ObtenerPorRolConCompaniaAsync(idCodigoRol, cancellationToken);

            var resultado = negociosConCompania
                .Select(tuple => new CompaniaNegocioConCompaniaDto(
                    tuple.Negocio.IdTenant,
                    tuple.Negocio.IdCompania,
                    tuple.Negocio.IdCompaniaRelacionada,
                    tuple.Negocio.IdCodigoRol,
                    tuple.Negocio.CodigoRol,
                    tuple.Negocio.NombreRol,
                    tuple.Negocio.Activo,
                    tuple.Negocio.FechaCreacion,
                    tuple.Negocio.FechaModificacion,
                    tuple.Compania.CodigoCompania,
                    tuple.Compania.RazonSocial,
                    (int)tuple.Compania.TipoCompania))
                .ToList();

            _loggerEventGrid.Info("Relaciones de negocio obtenidas exitosamente", new Dictionary<string, string>
            {
                { "IdCodigoRol", idCodigoRol.ToString() },
                { "TotalNegocios", resultado.Count.ToString() }
            });

            return this.Ok(resultado, $"Relaciones de negocio obtenidas exitosamente para el rol {idCodigoRol}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener las relaciones de negocio para el rol: {IdCodigoRol}", idCodigoRol);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener las relaciones de negocio");
        }
    }
}

