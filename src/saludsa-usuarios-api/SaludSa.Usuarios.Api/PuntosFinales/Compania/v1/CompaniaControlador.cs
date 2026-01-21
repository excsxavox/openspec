using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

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
    private readonly IObtenerJerarquiaCompaniasCasoDeUso _obtenerJerarquiaCompaniasCasoDeUso;
    private readonly IObtenerNegociosPorRolCasoDeUso _obtenerNegociosPorRolCasoDeUso;
    private readonly ILoggerPort _loggerEventGrid;

    private static class MensajesLogging
    {
        public const string AccionObtenerCompaniasJerarquia = "ObtenerCompaniasJerarquia";
        public const string AccionObtenerNegociosPorRol = "ObtenerNegociosPorRol";
        public const string SolicitudCompaniasJerarquia = "Solicitud de compañías de la jerarquía";
        public const string CompaniasObtenidasExitosamente = "Compañías obtenidas exitosamente";
        public const string SolicitudRelacionesNegocioPorRol = "Solicitud de relaciones de negocio por rol";
        public const string RelacionesNegocioObtenidasExitosamente = "Relaciones de negocio obtenidas exitosamente";
    }

    private static class MensajesError
    {
        public const string TokenInvalido = "Token inválido o no proporcionado";
        public const string NoInformacionTenant = "No se encontró información de tenant en el token";
        public const string IdCodigoRolInvalido = "ID de código de rol inválido";
        public const string IdCodigoRolVacio = "El ID de código de rol no puede estar vacío";
        public const string ParametroInvalido = "Parámetro inválido";
        public const string RelacionNegocioNoEncontrada = "Relación de negocio no encontrada";
        public const string ValidacionFallida = "Validación fallida";
        public const string ErrorObtenerCompaniasJerarquia = "Error al obtener las compañías de la jerarquía";
        public const string ErrorObtenerRelacionesNegocio = "Error al obtener las relaciones de negocio";
    }

    public CompaniaControlador(
        IObtenerJerarquiaCompaniasCasoDeUso obtenerJerarquiaCompaniasCasoDeUso,
        IObtenerNegociosPorRolCasoDeUso obtenerNegociosPorRolCasoDeUso,
        ILoggerPort loggerEventGrid)
    {
        _obtenerJerarquiaCompaniasCasoDeUso = obtenerJerarquiaCompaniasCasoDeUso;
        _obtenerNegociosPorRolCasoDeUso = obtenerNegociosPorRolCasoDeUso;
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
            var idTenant = ObtenerIdTenantDelToken();
            if (!idTenant.HasValue)
            {
                return this.BadRequest(MensajesError.TokenInvalido, MensajesError.NoInformacionTenant);
            }

            LogInfo(MensajesLogging.SolicitudCompaniasJerarquia, new Dictionary<string, string>
            {
                { "Accion", MensajesLogging.AccionObtenerCompaniasJerarquia },
                { "IdTenant", idTenant.Value.ToString() }
            });

            var resultado = await _obtenerJerarquiaCompaniasCasoDeUso.EjecutarAsync(idTenant.Value, cancellationToken);

            LogInfo(MensajesLogging.CompaniasObtenidasExitosamente, new Dictionary<string, string>
            {
                { "TotalCompanias", resultado.Count.ToString() }
            });

            return this.Ok(resultado, MensajesLogging.CompaniasObtenidasExitosamente);
        }
        catch (ArgumentException ex)
        {
            return this.BadRequest(MensajesError.ParametroInvalido, ex.Message);
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            return this.NotFound(MensajesError.RelacionNegocioNoEncontrada, new List<string> { ex.Message });
        }
        catch (ValidacionDominioExcepcion ex)
        {
            return this.BadRequest(MensajesError.ValidacionFallida, ex.Message);
        }
        catch (Exception ex)
        {
            return this.ErrorDesdeExcepcion(ex, MensajesError.ErrorObtenerCompaniasJerarquia);
        }
    }

    /// <summary>
    /// Obtiene las relaciones de negocio activas filtradas por ID de código de rol con información de compañía
    /// Solo retorna las relaciones de negocio que pertenecen a la jerarquía del usuario autenticado
    /// </summary>
    /// <remarks>
    /// Retorna todas las relaciones de negocio activas asociadas a un rol específico (IdCodigoRol)
    /// que pertenecen a la jerarquía del usuario autenticado (desde su compañía hacia abajo).
    /// Realiza un join con la tabla Compania para incluir información de la compañía asociada.
    /// El token debe incluirse en el header: Authorization: Bearer {token}
    /// </remarks>
    /// <param name="idCodigoRol">ID del código de rol para filtrar las relaciones de negocio</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de relaciones de negocio activas para el rol especificado con información de compañía</returns>
    /// <response code="200">Lista de relaciones de negocio obtenida exitosamente (puede estar vacía)</response>
    /// <response code="400">ID de código de rol inválido</response>
    /// <response code="401">Token inválido o no proporcionado</response>
    /// <response code="404">No se encontró la relación de negocio (tenant) o la compañía del usuario</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpGet("negocios/por-rol/{idCodigoRol:guid}")]
    [ProducesResponseType(typeof(RespuestaApi<List<CompaniaNegocioConCompaniaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerNegociosPorRol(
        Guid idCodigoRol,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (idCodigoRol == Guid.Empty)
            {
                return this.BadRequest(MensajesError.IdCodigoRolInvalido, MensajesError.IdCodigoRolVacio);
            }

            var idTenant = ObtenerIdTenantDelToken();
            if (!idTenant.HasValue)
            {
                return this.BadRequest(MensajesError.TokenInvalido, MensajesError.NoInformacionTenant);
            }

            LogInfo(MensajesLogging.SolicitudRelacionesNegocioPorRol, new Dictionary<string, string>
            {
                { "Accion", MensajesLogging.AccionObtenerNegociosPorRol },
                { "IdCodigoRol", idCodigoRol.ToString() },
                { "IdTenant", idTenant.Value.ToString() }
            });

            var resultado = await _obtenerNegociosPorRolCasoDeUso.EjecutarAsync(idTenant.Value, idCodigoRol, cancellationToken);

            LogInfo(MensajesLogging.RelacionesNegocioObtenidasExitosamente, new Dictionary<string, string>
            {
                { "IdCodigoRol", idCodigoRol.ToString() },
                { "TotalNegocios", resultado.Count.ToString() }
            });

            return this.Ok(resultado, $"Relaciones de negocio obtenidas exitosamente para el rol {idCodigoRol}");
        }
        catch (ArgumentException ex)
        {
            return this.BadRequest(MensajesError.ParametroInvalido, ex.Message);
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            return this.NotFound(MensajesError.RelacionNegocioNoEncontrada, new List<string> { ex.Message });
        }
        catch (ValidacionDominioExcepcion ex)
        {
            return this.BadRequest(MensajesError.ValidacionFallida, ex.Message);
        }
        catch (Exception ex)
        {
            return this.ErrorDesdeExcepcion(ex, MensajesError.ErrorObtenerRelacionesNegocio);
        }
    }

    private Guid? ObtenerIdTenantDelToken()
    {
        return User.ObtenerIdCompania();
    }

    private void LogInfo(string mensaje, Dictionary<string, string> propiedades)
    {
        _loggerEventGrid.Info(mensaje, propiedades);
    }
}

