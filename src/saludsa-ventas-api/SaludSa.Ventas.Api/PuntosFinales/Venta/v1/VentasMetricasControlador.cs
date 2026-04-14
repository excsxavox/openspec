using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.Extensiones;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para métricas del dashboard de ventas
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class VentasMetricasControlador : ControllerBase
{
    private static readonly Guid GuidDefaultDesarrollo = Guid.Parse("00000000-0000-0000-0000-000000000001");
    
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IConsultarMetricasVentasDashboardCasoDeUso _consultarMetricasDashboardCasoDeUso;

    public VentasMetricasControlador(
        ILoggerPort loggerEventGrid,
        IConsultarMetricasVentasDashboardCasoDeUso consultarMetricasDashboardCasoDeUso)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _consultarMetricasDashboardCasoDeUso = consultarMetricasDashboardCasoDeUso ?? throw new ArgumentNullException(nameof(consultarMetricasDashboardCasoDeUso));
    }

    /// <summary>
    /// Obtiene las métricas de ventas del usuario autenticado.
    /// Incluye conteos reales del día/semana/mes y, según perfil (claims o header <c>X-Nexsa-Codigos-Componente-Menu</c> con códigos GERENTE, VENDEDOR o COMISIONA), el bloque extendido del dashboard.
    /// </summary>
    [HttpGet("metricas")]
    [ProducesResponseType(typeof(RespuestaApi<MetricasVentasDashboardDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerMetricas(CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de métricas de ventas", new Dictionary<string, string>
            {
                { "Accion", "ObtenerMetricas" }
            });

            var idUsuarioGuid = ResolverIdUsuarioAutenticadoOGuidDesarrollo();

            var codigosComponente = User.ObtenerCodigosComponenteMenuParaMetricasVentas(Request.Headers);
            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;

            var metricas = await _consultarMetricasDashboardCasoDeUso.EjecutarAsync(
                idUsuarioGuid,
                idCompania,
                codigosComponente,
                cancellationToken);

            return this.Ok(metricas, "Métricas obtenidas exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener métricas de ventas",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });

            return this.ErrorDesdeExcepcion(ex, "Error al obtener métricas de ventas");
        }
    }

    /// <summary>
    /// Obtiene el identificador de usuario desde el JWT; si falla (p. ej. llamada local sin token), usa un GUID fijo de desarrollo y deja traza en log.
    /// </summary>
    /// <returns><see cref="Guid"/> del usuario autenticado o <see cref="GuidDefaultDesarrollo"/>.</returns>
    private Guid ResolverIdUsuarioAutenticadoOGuidDesarrollo()
    {
        try
        {
            return User.ObtenerIdUsuario();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("No se pudo obtener IdUsuario desde JWT; se usa GUID de desarrollo.", ex);
            return GuidDefaultDesarrollo;
        }
    }
}
