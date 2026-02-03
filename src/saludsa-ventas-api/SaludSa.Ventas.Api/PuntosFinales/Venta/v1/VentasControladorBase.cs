using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Clase base para controladores de ventas que comparte constantes y métodos comunes
/// </summary>
public abstract class VentasControladorBase : ControllerBase
{
    protected const string ClaveLogMensaje = "Mensaje";
    protected const string MensajeErrorAutorizacion = "Error de autorización";
    protected const string ContentTypeExcel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    protected readonly ILoggerPort LoggerEventGrid;

    protected VentasControladorBase(ILoggerPort loggerEventGrid)
    {
        LoggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Maneja excepciones de autorización de forma consistente
    /// </summary>
    protected IActionResult ManejarErrorAutorizacion(Exception ex, string accion)
    {
        LoggerEventGrid.Error($"{MensajeErrorAutorizacion} al {accion}", ex,
            new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
        return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
    }

    /// <summary>
    /// Maneja excepciones generales de forma consistente
    /// </summary>
    protected IActionResult ManejarErrorGeneral(Exception ex, string accion, Dictionary<string, string>? datosAdicionales = null)
    {
        var datosLog = new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } };
        if (datosAdicionales != null)
        {
            foreach (var dato in datosAdicionales)
            {
                datosLog[dato.Key] = dato.Value;
            }
        }

        LoggerEventGrid.Error($"Error al {accion}", ex, datosLog);
        return this.ErrorDesdeExcepcion(ex, $"Error al {accion}");
    }
}
