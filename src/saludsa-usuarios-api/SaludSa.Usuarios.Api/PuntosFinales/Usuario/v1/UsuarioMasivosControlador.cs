using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Infraestructura.Servicios;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

namespace SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;

/// <summary>
/// Controlador para operaciones masivas de usuarios
/// </summary>
[ApiController]
[Route("api/usuarios/v1")]
[Produces("application/json")]
[Authorize]
public class UsuarioMasivosControlador : UsuarioControladorBase
{
    private readonly ObtenerPlantillaUsuarioCasoDeUso _obtenerPlantillaUsuarioCasoDeUso;
    private readonly ExportarUsuariosCasoDeUso _exportarUsuariosCasoDeUso;
    private readonly ExcelExportService _excelExportService;

    /// <summary>
    /// Constructor del controlador de operaciones masivas de usuarios
    /// </summary>
    /// <param name="obtenerPlantillaUsuarioCasoDeUso">Caso de uso para obtener plantilla de usuarios</param>
    /// <param name="exportarUsuariosCasoDeUso">Caso de uso para exportar usuarios</param>
    /// <param name="excelExportService">Servicio para exportación a Excel</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    /// <param name="auditoria">Servicio de auditoría</param>
    public UsuarioMasivosControlador(
        ObtenerPlantillaUsuarioCasoDeUso obtenerPlantillaUsuarioCasoDeUso,
        ExportarUsuariosCasoDeUso exportarUsuariosCasoDeUso,
        ExcelExportService excelExportService,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria)
        : base(loggerEventGrid, auditoria)
    {
        _obtenerPlantillaUsuarioCasoDeUso = obtenerPlantillaUsuarioCasoDeUso;
        _exportarUsuariosCasoDeUso = exportarUsuariosCasoDeUso;
        _excelExportService = excelExportService;
    }

    /// <summary>
    /// Obtiene la plantilla Excel para carga masiva de usuarios
    /// </summary>
    /// <param name="idCompania">ID de la compañía para la cual se generará la plantilla (requerido)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Archivo Excel con la plantilla de carga masiva</returns>
    /// <response code="200">Plantilla Excel generada exitosamente</response>
    /// <response code="400">Error si el parámetro idCompania no es válido o si no se puede autenticar al usuario</response>
    /// <response code="500">Error al generar la plantilla</response>
    /// <remarks>
    /// Si el idCompania del parámetro difiere del idCompania del token del usuario, se registrará un log de auditoría.
    /// Esto permite identificar cuando un usuario está accediendo a información de una compañía diferente a la de su token.
    /// </remarks>
    [HttpGet("masivos/plantilla/{idCompania}")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerPlantilla(
        [FromRoute] Guid idCompania,
        CancellationToken cancellationToken)
    {
        try
        {
            // Validar parámetro idCompania
            if (idCompania == Guid.Empty)
            {
                _loggerEventGrid.Info("IdCompania inválido recibido como parámetro", new Dictionary<string, string>
                {
                    { ClaveAccion, AccionObtenerPlantilla },
                    { ClaveError, ErrorIdCompaniaInvalido },
                    { ClaveIdCompania, idCompania.ToString() }
                });
                return this.BadRequest("IdCompania inválido", "El parámetro idCompania es requerido y debe ser un GUID válido");
            }

            // Obtener IdCompania del token para comparación y auditoría
            var idCompaniaToken = User.ObtenerIdCompania();

            // Obtener IdUsuario para auditoría - requerido para seguridad
            Guid idUsuario;
            try
            {
                idUsuario = User.ObtenerIdUsuario();
            }
            catch (UnauthorizedAccessException ex)
            {
                _loggerEventGrid.Error("No se pudo obtener el ID de usuario del token", ex, new Dictionary<string, string>
                {
                    { ClaveAccion, AccionObtenerPlantilla },
                    { ClaveError, ErrorUsuarioIdNoEncontrado }
                });
                return this.BadRequest("Usuario no autenticado", "No se pudo obtener información del usuario desde el token de autenticación");
            }

            // Comparar y registrar auditoría si son diferentes
            if (idCompaniaToken.HasValue)
            {
                if (idCompaniaToken.Value != idCompania)
                {
                    // Log de advertencia: el usuario está accediendo a datos de otra compañía
                    _loggerEventGrid.Warning("IdCompania del parámetro difiere del token del usuario", new Dictionary<string, string>
                    {
                        { ClaveAccion, AccionObtenerPlantillaConCompaniaDiferente },
                        { "Advertencia", "CompaniaParametroDiferenteAToken" },
                        { "IdCompaniaToken", idCompaniaToken.Value.ToString() },
                        { "IdCompaniaParametro", idCompania.ToString() },
                        { "IdCompaniaUtilizado", idCompania.ToString() },
                        { "UsuarioId", idUsuario.ToString() },
                        { "Endpoint", "GET /api/usuarios/v1/masivos/plantilla" },
                        { "TipoDiscrepancia", "TokenVsParametro" }
                    });
                }
                else
                {
                    // Log informativo: operación normal, el idCompania coincide
                    _loggerEventGrid.Info("IdCompania del parámetro coincide con el token", new Dictionary<string, string>
                    {
                        { ClaveAccion, AccionObtenerPlantilla },
                        { ClaveIdCompania, idCompania.ToString() },
                        { "Coincidencia", "TokenYParametroIguales" }
                    });
                }
            }
            else
            {
                // Log de advertencia: no hay idCompania en el token
                _loggerEventGrid.Warning("No se encontró IdCompania en el token del usuario, usando parámetro", new Dictionary<string, string>
                {
                    { ClaveAccion, AccionObtenerPlantillaSinTokenCompania },
                    { "Advertencia", "TokenSinIdCompania" },
                    { "IdCompaniaParametro", idCompania.ToString() },
                    { "IdCompaniaUtilizado", idCompania.ToString() },
                    { "UsuarioId", idUsuario.ToString() }
                });
            }

            _loggerEventGrid.Info("Solicitud de descarga de plantilla Excel", new Dictionary<string, string>
            {
                { ClaveAccion, AccionDescargarPlantillaExcel },
                { "Tipo", "CargaMasivaUsuarios" },
                { ClaveIdCompania, idCompania.ToString() },
                { "OrigenIdCompania", "Parametro" },
                { "DiscrepanciaConToken", (idCompaniaToken.HasValue && idCompaniaToken.Value != idCompania).ToString() }
            });

            var excelBytes = await _obtenerPlantillaUsuarioCasoDeUso.EjecutarAsync(idCompania, cancellationToken);

            const string nombreArchivo = "plantilla usuarios.xlsx";
            const string tipoContenido = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

            _loggerEventGrid.Info("Plantilla Excel generada exitosamente", new Dictionary<string, string>
            {
                { "TamañoBytes", excelBytes.Length.ToString() },
                { "NombreArchivo", nombreArchivo },
                { ClaveIdCompania, idCompania.ToString() }
            });

            return File(excelBytes, tipoContenido, nombreArchivo);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al generar la plantilla Excel", ex, new Dictionary<string, string>
            {
                { ClaveAccion, AccionDescargarPlantillaExcel },
                { ClaveIdCompania, idCompania.ToString() }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al generar la plantilla Excel");
        }
    }

    /// <summary>
    /// Exporta usuarios a Excel con los mismos filtros que el método Listar
    /// </summary>
    /// <param name="perfil">Filtro por perfil</param>
    /// <param name="estado">Filtro por estado (ACTIVO/INACTIVO)</param>
    /// <param name="identificacion">Filtro por identificación (opcional)</param>
    /// <param name="correo">Filtro por correo (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Archivo Excel con los usuarios</returns>
    /// <response code="200">Archivo Excel generado exitosamente</response>
    /// <response code="400">Error de validación en los parámetros</response>
    [HttpGet("exportar")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Exportar(
        [FromQuery] string? perfil = null,
        [FromQuery] string? estado = null,
        [FromQuery] string? identificacion = null,
        [FromQuery] string? correo = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener todos los usuarios con filtros
            var usuarios = await _exportarUsuariosCasoDeUso.EjecutarAsync(
                perfil,
                estado,
                identificacion,
                correo,
                cancellationToken);

            if (usuarios.Count == 0)
            {
                _loggerEventGrid.Info("No se encontraron usuarios para exportar", new Dictionary<string, string>
                {
                    { ClaveAccion, AccionExportarUsuarios },
                    { ClaveError, ErrorNoHayDatos }
                });
                return this.BadRequest("No se encontraron usuarios para exportar", "No hay datos");
            }

            // Generar archivo Excel
            var excelBytes = _excelExportService.ExportarUsuarios(usuarios);

            // Generar nombre de archivo con fecha y hora
            var nombreArchivo = $"Usuarios_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            _loggerEventGrid.Info("Exportación completada", new Dictionary<string, string>
            {
                { ClaveAccion, AccionExportarUsuarios },
                { ClaveCantidadUsuarios, usuarios.Count.ToString() }
            });

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombreArchivo);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar usuarios a Excel", ex, new Dictionary<string, string>
            {
                { ClaveAccion, AccionExportarUsuarios }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al exportar usuarios a Excel");
        }
    }
}
