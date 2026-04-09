using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.Extensiones;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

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
    private readonly ConsultarMetricasVentasDashboardCasoDeUso _consultarMetricasDashboardCasoDeUso;

    public VentasMetricasControlador(
        ILoggerPort loggerEventGrid,
        ConsultarMetricasVentasDashboardCasoDeUso consultarMetricasDashboardCasoDeUso)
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

            // Obtener IdUsuario del token JWT o usar default para desarrollo
            Guid idUsuarioGuid;
            try
            {
                idUsuarioGuid = User.ObtenerIdUsuario();
            }
            catch (Exception ex)
            {
                // Para desarrollo sin JWT, usar un GUID por defecto
                idUsuarioGuid = GuidDefaultDesarrollo;
                _loggerEventGrid.Error("No se pudo obtener IdUsuario desde JWT; se usa GUID de desarrollo.", ex);
            }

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
}
