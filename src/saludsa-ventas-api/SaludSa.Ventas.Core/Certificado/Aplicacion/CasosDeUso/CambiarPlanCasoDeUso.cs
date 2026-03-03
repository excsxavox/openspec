using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para cambiar el plan de una venta
/// Cancela la venta actual y crea una nueva venta con los datos proporcionados
/// </summary>
public class CambiarPlanCasoDeUso : ICambiarPlanCasoDeUso
{
    private const string EstadoCancelado = "CANCELADO";
    private const string ObservacionCambioPlan = "Venta cancelada por cambio de plan";
    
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
    /// <returns>Resultado con la nueva venta creada y la venta cancelada</returns>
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

            // Convertir usuarioAuditoria (string) a int para el servicio
            // Si no se puede convertir, usar 0 como valor por defecto
            var usuarioIdInt = ConvertirUsuarioIdAInt(usuarioAuditoria);

            // Actualizar estado de la venta actual a CANCELADO
            var actualizado = await _servicioVenta.ActualizarEstadoAsync(
                request.IdVentaActual,
                EstadoCancelado,
                usuarioIdInt,
                ObservacionCambioPlan,
                idContratoAffinity: null,
                idCatTipoVenta: null,
                cancellationToken);

            if (!actualizado)
            {
                return Resultado<CambiarPlanResponse>.Fallo(
                    "No se pudo cancelar la venta actual");
            }

            _loggerEventGrid.Info("Venta cancelada exitosamente", new Dictionary<string, string>
            {
                { "IdVentaCancelada", request.IdVentaActual.ToString() },
                { "EstadoAnterior", estadoActual.EstadoActual },
                { "EstadoNuevo", EstadoCancelado }
            });

            // Crear nueva venta usando el caso de uso existente
            var resultadoNuevaVenta = await _crearVentaConClienteCasoDeUso.EjecutarAsync(
                request.DatosNuevaVenta,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoNuevaVenta.EsFallido)
            {
                _loggerEventGrid.Error("Error al crear nueva venta después de cancelar la anterior", null,
                    new Dictionary<string, string>
                    {
                        { "IdVentaCancelada", request.IdVentaActual.ToString() },
                        { "Errores", string.Join("; ", resultadoNuevaVenta.Errores) }
                    });

                return Resultado<CambiarPlanResponse>.Fallo(
                    $"La venta fue cancelada pero no se pudo crear la nueva venta: {string.Join("; ", resultadoNuevaVenta.Errores)}");
            }

            var nuevaVenta = resultadoNuevaVenta.Valor!;

            _loggerEventGrid.Info("Cambio de plan completado exitosamente", new Dictionary<string, string>
            {
                { "IdVentaCancelada", request.IdVentaActual.ToString() },
                { "IdNuevaVenta", nuevaVenta.Venta?.IdVentas.ToString() ?? "No creada" },
                { "EstadoAnterior", estadoActual.EstadoActual }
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

    /// <summary>
    /// Convierte el usuarioId de string a int para el servicio
    /// Si no se puede convertir, retorna 0 como valor por defecto
    /// </summary>
    private static int ConvertirUsuarioIdAInt(string usuarioAuditoria)
    {
        // Intentar convertir Guid a int usando hash code
        if (Guid.TryParse(usuarioAuditoria, out var guidUsuario))
        {
            // Usar el hash code del Guid como int (puede tener colisiones pero es aceptable para auditoría)
            return Math.Abs(guidUsuario.GetHashCode());
        }

        // Si es un número, intentar parsearlo directamente
        if (int.TryParse(usuarioAuditoria, out var usuarioIdInt))
        {
            return usuarioIdInt;
        }

        // Valor por defecto si no se puede convertir
        return 0;
    }
}
