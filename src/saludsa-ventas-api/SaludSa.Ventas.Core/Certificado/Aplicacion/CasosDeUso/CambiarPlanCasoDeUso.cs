using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para cambiar el plan de una venta.
/// Crea una nueva venta con los datos proporcionados sin modificar el estado de la venta origen.
/// </summary>
public class CambiarPlanCasoDeUso : ICambiarPlanCasoDeUso
{
    private readonly IServicioVenta _servicioVenta;
    private readonly CrearVentaConClienteCasoDeUso _crearVentaConClienteCasoDeUso;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="servicioVenta">Servicio para operaciones de estado de venta</param>
    /// <param name="crearVentaConClienteCasoDeUso">Caso de uso para crear venta con cliente</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public CambiarPlanCasoDeUso(
        IServicioVenta servicioVenta,
        CrearVentaConClienteCasoDeUso crearVentaConClienteCasoDeUso,
        ILoggerPort loggerEventGrid)
    {
        _servicioVenta = servicioVenta ?? throw new ArgumentNullException(nameof(servicioVenta));
        _crearVentaConClienteCasoDeUso = crearVentaConClienteCasoDeUso ?? throw new ArgumentNullException(nameof(crearVentaConClienteCasoDeUso));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta el cambio de plan de una venta
    /// </summary>
    /// <param name="request">Request con ID de venta actual y datos de nueva venta</param>
    /// <param name="idCompania">ID de la compañía obtenido del token JWT</param>
    /// <param name="usuarioAuditoria">Usuario de auditoría obtenido del token JWT</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado con la nueva venta creada y referencia a la venta origen (sin alterar su estado).</returns>
    public async Task<Resultado<CambiarPlanResponse>> EjecutarAsync(
        CambiarPlanRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Iniciando cambio de plan de venta", new Dictionary<string, string>
            {
                { "IdVentaActual", request.IdVentaActual.ToString() },
                { "IdCompania", idCompania.ToString() },
                { "UsuarioAuditoria", usuarioAuditoria }
            });

            // Obtener estado actual de la venta
            var estadoActual = await _servicioVenta.ObtenerEstadoActualAsync(
                request.IdVentaActual,
                cancellationToken);

            if (estadoActual == null)
            {
                return Resultado<CambiarPlanResponse>.Fallo(
                    $"La venta {request.IdVentaActual} no existe");
            }

            // Crear nueva venta usando el caso de uso existente
            var resultadoNuevaVenta = await _crearVentaConClienteCasoDeUso.EjecutarAsync(
                request.DatosNuevaVenta,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoNuevaVenta.EsFallido)
            {
                _loggerEventGrid.Error("Error al crear nueva venta en cambio de plan", null,
                    new Dictionary<string, string>
                    {
                        { "IdVentaOrigen", request.IdVentaActual.ToString() },
                        { "Errores", string.Join("; ", resultadoNuevaVenta.Errores) }
                    });

                return Resultado<CambiarPlanResponse>.Fallo(
                    $"No se pudo crear la nueva venta: {string.Join("; ", resultadoNuevaVenta.Errores)}");
            }

            var nuevaVenta = resultadoNuevaVenta.Valor!;

            _loggerEventGrid.Info("Cambio de plan completado exitosamente", new Dictionary<string, string>
            {
                { "IdVentaOrigen", request.IdVentaActual.ToString() },
                { "IdNuevaVenta", nuevaVenta.Venta?.IdVentas.ToString() ?? "No creada" },
                { "EstadoVentaOrigen", estadoActual.EstadoActual }
            });

            // Construir respuesta
            var response = new CambiarPlanResponse(
                NuevaVenta: nuevaVenta,
                IdVentaCancelada: request.IdVentaActual,
                EstadoAnteriorVentaCancelada: estadoActual.EstadoActual,
                Mensaje: "Cambio de plan generado exitosamente.");

            return Resultado<CambiarPlanResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al cambiar plan de venta", ex,
                new Dictionary<string, string>
                {
                    { "IdVentaActual", request.IdVentaActual.ToString() },
                    { "Mensaje", ex.Message }
                });

            return Resultado<CambiarPlanResponse>.Fallo(
                $"Error al cambiar plan de venta: {ex.Message}");
        }
    }
}
