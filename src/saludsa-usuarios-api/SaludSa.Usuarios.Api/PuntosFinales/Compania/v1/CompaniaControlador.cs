using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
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
    private readonly IObtenerNegociosCasoDeUso _obtenerNegociosCasoDeUso;
    private readonly ILoggerPort _loggerEventGrid;

    private static class MensajesLogging
    {
        public const string AccionObtenerCompaniasJerarquia = "ObtenerCompaniasJerarquia";
        public const string AccionObtenerNegociosPorRol = "ObtenerNegociosPorRol";
        public const string AccionObtenerNegocios = "ObtenerNegocios";
        public const string SolicitudCompaniasJerarquia = "Solicitud de compañías de la jerarquía";
        public const string CompaniasObtenidasExitosamente = "Compañías obtenidas exitosamente";
        public const string SolicitudRelacionesNegocioPorRol = "Solicitud de relaciones de negocio por rol";
        public const string SolicitudRelacionesNegocio = "Solicitud de relaciones de negocio con filtros opcionales";
        public const string RelacionesNegocioObtenidasExitosamente = "Relaciones de negocio obtenidas exitosamente";
    }

    private static class ClavesLogging
    {
        public const string IdCodigoRol = "IdCodigoRol";
        public const string IdAffinity = "IdAffinity";
        public const string IdTenant = "IdTenant";
        public const string Accion = "Accion";
        public const string TotalNegocios = "TotalNegocios";
        public const string TotalCompanias = "TotalCompanias";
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

    /// <summary>
    /// Constructor del controlador de compañías
    /// </summary>
    /// <param name="obtenerJerarquiaCompaniasCasoDeUso">Caso de uso para obtener jerarquía de compañías</param>
    /// <param name="obtenerNegociosPorRolCasoDeUso">Caso de uso para obtener negocios por rol</param>
    /// <param name="obtenerNegociosCasoDeUso">Caso de uso para obtener negocios</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public CompaniaControlador(
        IObtenerJerarquiaCompaniasCasoDeUso obtenerJerarquiaCompaniasCasoDeUso,
        IObtenerNegociosPorRolCasoDeUso obtenerNegociosPorRolCasoDeUso,
        IObtenerNegociosCasoDeUso obtenerNegociosCasoDeUso,
        ILoggerPort loggerEventGrid)
    {
        _obtenerJerarquiaCompaniasCasoDeUso = obtenerJerarquiaCompaniasCasoDeUso;
        _obtenerNegociosPorRolCasoDeUso = obtenerNegociosPorRolCasoDeUso;
        _obtenerNegociosCasoDeUso = obtenerNegociosCasoDeUso;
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
                { ClavesLogging.Accion, MensajesLogging.AccionObtenerCompaniasJerarquia },
                { ClavesLogging.IdTenant, idTenant.Value.ToString() }
            });

            var resultado = await _obtenerJerarquiaCompaniasCasoDeUso.EjecutarAsync(idTenant.Value, cancellationToken);

            LogInfo(MensajesLogging.CompaniasObtenidasExitosamente, new Dictionary<string, string>
            {
                { ClavesLogging.TotalCompanias, resultado.Count.ToString() }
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
    /// Obtiene las relaciones de negocio activas filtradas por ID de código de rol con información de compañía y paginación
    /// Solo retorna las relaciones de negocio que pertenecen a la jerarquía del usuario autenticado
    /// </summary>
    /// <remarks>
    /// Retorna las relaciones de negocio activas asociadas a un rol específico (IdCodigoRol)
    /// que pertenecen a la jerarquía del usuario autenticado (desde su compañía hacia abajo).
    /// Realiza un join con la tabla Compania para incluir información de la compañía asociada.
    /// El token debe incluirse en el header: Authorization: Bearer {token}
    /// 
    /// Ejemplos de uso:
    /// - Listar primera página: GET /negocios/por-rol/{idCodigoRol}?pagina=1&tamanoPagina=10
    /// - Listar segunda página: GET /negocios/por-rol/{idCodigoRol}?pagina=2&tamanoPagina=20
    /// - Filtrar por nombre: GET /negocios/por-rol/{idCodigoRol}?pagina=1&tamanoPagina=10&nombreCompania=Salud
    /// </remarks>
    /// <param name="idCodigoRol">ID del código de rol para filtrar las relaciones de negocio</param>
    /// <param name="pagina">Número de página (mínimo 1, opcional, por defecto 1)</param>
    /// <param name="tamanoPagina">Tamaño de página (entre 1 y 100, opcional, por defecto 10)</param>
    /// <param name="nombreCompania">Filtro opcional por nombre de compañía (búsqueda parcial, case-insensitive)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta paginada de relaciones de negocio activas para el rol especificado con información de compañía</returns>
    /// <response code="200">Lista paginada de relaciones de negocio obtenida exitosamente</response>
    /// <response code="400">ID de código de rol inválido o parámetros de paginación inválidos</response>
    /// <response code="401">Token inválido o no proporcionado</response>
    /// <response code="404">No se encontró la relación de negocio (tenant) o la compañía del usuario</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpGet("negocios/por-rol/{idCodigoRol:guid}")]
    [ValidarPaginacion]
    [ProducesResponseType(typeof(RespuestaApi<NegociosPorRolPaginadosRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerNegociosPorRol(
        [FromRoute] Guid idCodigoRol,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        [FromQuery] string? nombreCompania = null,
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

            // Crear solicitud con paginación (valores por defecto si no vienen)
            var solicitud = new ListarNegociosPorRolSolicitud(
                IdCodigoRol: idCodigoRol,
                Page: pagina ?? 1,
                PageSize: tamanoPagina ?? 10,
                NombreCompania: string.IsNullOrWhiteSpace(nombreCompania) ? null : nombreCompania.Trim()
            );

            var logData = new Dictionary<string, string>
            {
                { ClavesLogging.Accion, MensajesLogging.AccionObtenerNegociosPorRol },
                { ClavesLogging.IdCodigoRol, idCodigoRol.ToString() },
                { ClavesLogging.IdTenant, idTenant.Value.ToString() },
                { "Pagina", solicitud.Page.ToString() },
                { "TamanoPagina", solicitud.PageSize.ToString() }
            };

            if (!string.IsNullOrWhiteSpace(solicitud.NombreCompania))
            {
                logData["NombreCompania"] = solicitud.NombreCompania;
            }

            LogInfo(MensajesLogging.SolicitudRelacionesNegocioPorRol, logData);

            var resultado = await _obtenerNegociosPorRolCasoDeUso.EjecutarAsync(idTenant.Value, solicitud, cancellationToken);

            LogInfo(MensajesLogging.RelacionesNegocioObtenidasExitosamente, new Dictionary<string, string>
            {
                { ClavesLogging.IdCodigoRol, idCodigoRol.ToString() },
                { ClavesLogging.TotalNegocios, resultado.TotalRegistros.ToString() },
                { "Pagina", resultado.NumeroPagina.ToString() },
                { "TamanoPagina", resultado.TamanoPagina.ToString() },
                { "TotalPaginas", resultado.TotalPaginas.ToString() }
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

    /// <summary>
    /// Obtiene las relaciones de negocio activas con filtros opcionales (rol y Affinity) con información de compañía
    /// Solo retorna las relaciones de negocio que pertenecen a la jerarquía del usuario autenticado
    /// </summary>
    /// <remarks>
    /// Retorna todas las relaciones de negocio activas con filtros opcionales:
    /// - Si se proporciona idCodigoRol: filtra por rol específico
    /// - Si se proporciona idAffinity: filtra por Affinity específico
    /// - Si se proporcionan ambos: filtra por rol Y Affinity (AND)
    /// - Si no se proporcionan filtros: retorna todos los negocios de la jerarquía
    /// Solo retorna relaciones que pertenecen a la jerarquía del usuario autenticado (desde su compañía hacia abajo).
    /// Realiza un join con la tabla Compania para incluir información de la compañía asociada.
    /// El token debe incluirse en el header: Authorization: Bearer {token}
    /// </remarks>
    /// <param name="idCodigoRol">Filtro opcional por ID de código de rol</param>
    /// <param name="idAffinity">Filtro opcional por ID de Affinity</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de relaciones de negocio activas con información de compañía</returns>
    /// <response code="200">Lista de relaciones de negocio obtenida exitosamente (puede estar vacía)</response>
    /// <response code="401">Token inválido o no proporcionado</response>
    /// <response code="404">No se encontró la relación de negocio (tenant) o la compañía del usuario</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpGet("negocios")]
    [ProducesResponseType(typeof(RespuestaApi<List<CompaniaNegocioConCompaniaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerNegocios(
        [FromQuery] Guid? idCodigoRol = null,
        [FromQuery] int? idAffinity = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idTenant = ObtenerIdTenantDelToken();
            if (!idTenant.HasValue)
            {
                return this.BadRequest(MensajesError.TokenInvalido, MensajesError.NoInformacionTenant);
            }

            var filtrosInfo = new Dictionary<string, string>
            {
                { ClavesLogging.Accion, MensajesLogging.AccionObtenerNegocios },
                { ClavesLogging.IdTenant, idTenant.Value.ToString() }
            };

            if (idCodigoRol.HasValue)
            {
                filtrosInfo[ClavesLogging.IdCodigoRol] = idCodigoRol.Value.ToString();
            }

            if (idAffinity.HasValue)
            {
                filtrosInfo[ClavesLogging.IdAffinity] = idAffinity.Value.ToString();
            }

            LogInfo(MensajesLogging.SolicitudRelacionesNegocio, filtrosInfo);

            var resultado = await _obtenerNegociosCasoDeUso.EjecutarAsync(
                idTenant.Value,
                idCodigoRol,
                idAffinity,
                cancellationToken);

            LogInfo(MensajesLogging.RelacionesNegocioObtenidasExitosamente, new Dictionary<string, string>
            {
                { ClavesLogging.TotalNegocios, resultado.Count.ToString() },
                { ClavesLogging.IdCodigoRol, idCodigoRol?.ToString() ?? "null" },
                { ClavesLogging.IdAffinity, idAffinity?.ToString() ?? "null" }
            });

            var mensaje = ConstruirMensajeExito(idCodigoRol, idAffinity);
            return this.Ok(resultado, mensaje);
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

    private static string ConstruirMensajeExito(Guid? idCodigoRol, int? idAffinity)
    {
        if (idCodigoRol.HasValue && idAffinity.HasValue)
        {
            return $"Relaciones de negocio obtenidas exitosamente para el rol {idCodigoRol} y Affinity {idAffinity}";
        }

        if (idCodigoRol.HasValue)
        {
            return $"Relaciones de negocio obtenidas exitosamente para el rol {idCodigoRol}";
        }

        if (idAffinity.HasValue)
        {
            return $"Relaciones de negocio obtenidas exitosamente para Affinity {idAffinity}";
        }

        return "Relaciones de negocio obtenidas exitosamente";
    }
}

