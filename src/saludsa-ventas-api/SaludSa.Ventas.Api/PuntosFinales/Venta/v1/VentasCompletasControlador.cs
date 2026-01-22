using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Infraestructura.CasosDeUso;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para operaciones CRUD de ventas completas
/// </summary>
[ApiController]
[Authorize]
[ValidarPaginacion]
[Route("api/ventas/v1")]
public class VentasCompletasControlador : ControllerBase
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogAccion = "Accion";
    private const string MensajeErrorAutorizacion = "Error de autorización";
    private const string MensajeErrorGuardarVenta = "Error al guardar venta completa";
    private const string MensajeErrorActualizarVenta = "Error al actualizar venta completa";
    private const string UsuarioSistema = "sistema";
    private static readonly Guid GuidDefaultDesarrollo = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly ILoggerPort _loggerEventGrid;
    private readonly DependenciasCasosDeUsoVentas _casosDeUso;
    private readonly IConsultarVentasCompletasCasoDeUso _consultarVentasCompletasCasoDeUso;
    private readonly ExcelExportVentasService _excelExportService;

    /// <summary>
    /// Record para agrupar las dependencias de casos de uso del controlador
    /// </summary>
    public sealed record DependenciasCasosDeUsoVentas(
        GuardarVentaCompletaCasoDeUso GuardarVentaCompleta,
        ActualizarVentaCompletaCasoDeUso ActualizarVentaCompleta,
        ConsultarVentasCompletasCasoDeUso ConsultarVentasCompletas,
        ConsultarDireccionesBienesActivasCasoDeUso ConsultarDireccionesBienesActivas);

    public VentasCompletasControlador(
        ILoggerPort loggerEventGrid,
        DependenciasCasosDeUsoVentas casosDeUso,
        IConsultarVentasCompletasCasoDeUso consultarVentasCompletasCasoDeUso,
        ExcelExportVentasService excelExportService)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _casosDeUso = casosDeUso ?? throw new ArgumentNullException(nameof(casosDeUso));
        _consultarVentasCompletasCasoDeUso = consultarVentasCompletasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasCompletasCasoDeUso));
        _excelExportService = excelExportService ?? throw new ArgumentNullException(nameof(excelExportService));
    }

    /// <summary>
    /// Crea una venta completa con todas sus relaciones
    /// </summary>
    [HttpPost("ventas")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(RespuestaApi<GuardarVentaCompletaResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearVentaCompleta(
        [FromBody] GuardarVentaCompletaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Creación de venta completa", new Dictionary<string, string>
            {
                { ClaveLogAccion, "CrearVentaCompleta" }
            });

            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;
            var usuarioAuditoria = User.Identity?.Name ?? UsuarioSistema;

            var resultado = await _casosDeUso.GuardarVentaCompleta.EjecutarAsync(
                request, idCompania, usuarioAuditoria, cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest(MensajeErrorGuardarVenta, resultado.Errores);
            }

            if (resultado.Valor == null)
            {
                return this.BadRequest(MensajeErrorGuardarVenta, "No se pudo crear la venta completa");
            }

            return this.Created(resultado.Valor, "Venta completa creada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error($"{MensajeErrorAutorizacion} al guardar venta completa", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(MensajeErrorGuardarVenta, ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.ErrorDesdeExcepcion(ex, MensajeErrorGuardarVenta);
        }
    }

    /// <summary>
    /// Actualiza una venta completa con actualización parcial
    /// </summary>
    [HttpPut("ventas/{idVenta}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(RespuestaApi<GuardarVentaCompletaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ActualizarVentaCompleta(
        Guid idVenta,
        [FromBody] ActualizarVentaCompletaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Actualización parcial de venta completa", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ActualizarVentaCompleta" },
                { "IdVentas", idVenta.ToString() }
            });

            request.IdVentas = idVenta;

            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;
            var usuarioAuditoria = User.Identity?.Name ?? UsuarioSistema;

            var resultado = await _casosDeUso.ActualizarVentaCompleta.EjecutarAsync(
                request, idCompania, usuarioAuditoria, cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest(MensajeErrorActualizarVenta, resultado.Errores);
            }

            if (resultado.Valor == null)
            {
                return this.BadRequest(MensajeErrorActualizarVenta, "No se pudo actualizar la venta completa");
            }

            return this.Ok(resultado.Valor, "Venta completa actualizada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error($"{MensajeErrorAutorizacion} al actualizar venta completa", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(MensajeErrorActualizarVenta, ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.ErrorDesdeExcepcion(ex, MensajeErrorActualizarVenta);
        }
    }

    /// <summary>
    /// Consulta ventas completas con todas sus relaciones y validaciones para mostrar modales
    /// </summary>
    [HttpPost("ventas/consultar")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<VentaCompletaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<VentaCompletaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarVentas(
        [FromBody] ConsultarVentasCompletasRequest? request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener IdCompania del token del usuario autenticado
            var idCompaniaUsuario = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;

            // Crear request para el caso de uso
            var requestOrquestado = new ConsultarVentasCompletasOrquestadoRequest(
                Filtros: request,
                IdCompaniaUsuario: idCompaniaUsuario,
                Pagina: pagina,
                TamanoPagina: tamanoPagina);

            // Ejecutar caso de uso
            var resultado = await _consultarVentasCompletasCasoDeUso.EjecutarAsync(requestOrquestado, cancellationToken);

            // Retornar resultado
            if (resultado.EsExitoso && resultado.Valor != null)
            {
                return this.Ok(resultado.Valor, "Consulta completada exitosamente");
            }

            return this.BadRequest("Error al consultar ventas completas", resultado.Error ?? "Error desconocido");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error($"{MensajeErrorAutorizacion} al consultar ventas completas", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar ventas completas", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.ErrorDesdeExcepcion(ex, "Error al consultar ventas completas");
        }
    }

    /// <summary>
    /// Exporta ventas a Excel con filtros aplicados
    /// </summary>
    /// <param name="request">Filtros de búsqueda (mismos que ConsultarVentas)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Archivo Excel con las ventas filtradas</returns>
    [HttpPost("ventas/exportar")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarVentas(
        [FromBody] ConsultarVentasCompletasRequest? request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Exportación de ventas a Excel", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ExportarVentas" }
            });

            var idCompaniaUsuario = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;

            // Usar el caso de uso para consultar todas las ventas sin paginación
            var requestOrquestado = new ConsultarVentasCompletasOrquestadoRequest(
                Filtros: request,
                IdCompaniaUsuario: idCompaniaUsuario,
                Pagina: null,
                TamanoPagina: null);

            var resultado = await _consultarVentasCompletasCasoDeUso.EjecutarAsync(requestOrquestado, cancellationToken);

            if (!resultado.EsExitoso || resultado.Valor == null)
            {
                return this.BadRequest("Error al consultar ventas", resultado.Error ?? "Error desconocido");
            }

            var ventas = resultado.Valor!.Datos ?? new List<VentaCompletaDto>();

            if (ventas.Count == 0)
            {
                _loggerEventGrid.Info("No se encontraron ventas para exportar", new Dictionary<string, string>
                {
                    { ClaveLogAccion, "ExportarVentas" },
                    { "Error", "No hay datos" }
                });
                return this.BadRequest("No se encontraron ventas para exportar", "No hay datos");
            }

            // Generar archivo Excel
            var excelBytes = _excelExportService.ExportarVentas(ventas);

            // Generar nombre de archivo con fecha y hora
            var nombreArchivo = $"Ventas_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            _loggerEventGrid.Info("Exportación completada", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ExportarVentas" },
                { "CantidadVentas", ventas.Count.ToString() }
            });

            return new FileContentResult(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
            {
                FileDownloadName = nombreArchivo
            };
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error(
                $"{MensajeErrorAutorizacion} al exportar ventas",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al exportar ventas a Excel",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al exportar ventas a Excel");
        }
    }
}
