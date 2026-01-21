using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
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
    private readonly ConsultarMetricasVentasCasoDeUso _consultarMetricasCasoDeUso;

    public VentasMetricasControlador(
        ILoggerPort loggerEventGrid,
        ConsultarMetricasVentasCasoDeUso consultarMetricasCasoDeUso)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _consultarMetricasCasoDeUso = consultarMetricasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarMetricasCasoDeUso));
    }

    /// <summary>
    /// Obtiene las métricas de ventas del vendedor actual
    /// (ventas del día, semana, mes y meta mensual)
    /// </summary>
    [HttpGet("metricas")]
    [ProducesResponseType(typeof(RespuestaApi<MetricasVentasDto>), StatusCodes.Status200OK)]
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
            catch
            {
                // Para desarrollo sin JWT, usar un GUID por defecto
                idUsuarioGuid = GuidDefaultDesarrollo;
            }

            var metricas = await _consultarMetricasCasoDeUso.EjecutarAsync(
                idUsuarioGuid,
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
