using System.Globalization;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Dtos.ConsultarActividadReciente;
using SaludSa.Ventas.Core.Certificado.Dominio.Entidades;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar la actividad reciente de un cliente o vendedor (ventas y última gestión de cada API CustomerSupport)
/// </summary>
public class ConsultarActividadRecienteCasoDeUso : IConsultarActividadRecienteCasoDeUso
{
    private const string KeyMensaje = "Mensaje";
    private static readonly CultureInfo CulturaFecha = new("es-ES");
    private static readonly CultureInfo CulturaHora = new("en-US");

    private readonly IVentaRepositorio _repositorio;
    private readonly IDependenciasServiciosCustomerSupportFichaCliente _serviciosCustomerSupport;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso
    /// </summary>
    public ConsultarActividadRecienteCasoDeUso(
        IVentaRepositorio repositorio,
        IDependenciasServiciosCustomerSupportFichaCliente serviciosCustomerSupport,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _serviciosCustomerSupport = serviciosCustomerSupport ?? throw new ArgumentNullException(nameof(serviciosCustomerSupport));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de actividad reciente (ventas + última gestión de incidentes, control calidad, citas, atención al cliente y campaña de bienvenida)
    /// </summary>
    public async Task<ConsultarActividadRecienteResponse> EjecutarAsync(
        ConsultarActividadRecienteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var todasLasActividades = new List<ActividadRecienteDto>();

            // 1. Actividades desde ventas
            var filtros = new ConsultarVentasFiltros(
                IdCliente: request.IdCliente,
                IdVendedor: request.IdVendedor
            );
            var ventas = await _repositorio.ConsultarTodosAsync(filtros, cancellationToken);
            var ventasRecientes = ventas
                .OrderByDescending(v => v.FechaCreacion)
                .Take(request.Limite)
                .ToList();

            foreach (var v in ventasRecientes)
            {
                var actividad = new ActividadReciente
                {
                    IdVenta = v.IdVentas,
                    FechaCreacion = v.FechaCreacion,
                    IdCatEstado = v.IdCatEstado,
                    IdCatPeriodicidadPago = v.IdCatPeriodicidadPago,
                    IdPlan = v.IdPlan,
                    IdCompania = v.IdCompania
                };
                todasLasActividades.Add(MapearActividadADto(actividad));
            }

            // 2. Última gestión de cada API CustomerSupport (solo si hay IdCliente)
            var idClienteStr = request.IdCliente?.ToString() ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(idClienteStr))
            {
                var incidentesTask = _serviciosCustomerSupport.Incidentes.ObtenerIncidentesAsync(idClienteStr, cancellationToken);
                var controlCalidadTask = _serviciosCustomerSupport.ControlCalidad.ObtenerControlCalidadAsync(idClienteStr, cancellationToken);
                var citasTask = _serviciosCustomerSupport.Citas.ObtenerCitasAsync(idClienteStr, cancellationToken);
                var customerServiceTask = _serviciosCustomerSupport.CustomerService.ObtenerCustomerServiceAsync(idClienteStr, cancellationToken);
                var welcomeCampaignTask = _serviciosCustomerSupport.WelcomeCampaign.ObtenerWelcomeCampaignAsync(idClienteStr, cancellationToken);

                await Task.WhenAll(incidentesTask, controlCalidadTask, citasTask, customerServiceTask, welcomeCampaignTask).ConfigureAwait(false);

                var incidentes = await incidentesTask;
                var controlCalidad = await controlCalidadTask;
                var citas = await citasTask;
                var customerService = await customerServiceTask;
                var welcomeCampaign = await welcomeCampaignTask;

                // Tomar el primero (última gestión) de cada lista
                if (incidentes.Count > 0)
                {
                    var i = incidentes[0];
                    var (fecha, hora, fechaOrden) = FormatearFechaDesdeString(i.EntryDate ?? i.IncidentDate);
                    todasLasActividades.Add(new ActividadRecienteDto
                    {
                        Fecha = fecha,
                        Hora = hora,
                        Titulo = i.Title,
                        Sponsor = i.CompanyName,
                        Estado = i.Status,
                        TipoActividad = "Incidente",
                        FechaOrden = fechaOrden
                    });
                }

                if (controlCalidad.Count > 0)
                {
                    var r = controlCalidad[0];
                    var (fecha, hora, fechaOrden) = FormatearFechaDesdeString(r.EntryDate);
                    todasLasActividades.Add(new ActividadRecienteDto
                    {
                        Fecha = fecha,
                        Hora = hora,
                        Titulo = r.Title,
                        Sponsor = r.CompanyName,
                        Estado = "Completado",
                        TipoActividad = "ControlCalidad",
                        FechaOrden = fechaOrden
                    });
                }

                if (citas.Count > 0)
                {
                    var c = citas[0];
                    var (fecha, hora, fechaOrden) = FormatearFechaDesdeString(c.EventDate ?? c.AppointmentDate);
                    todasLasActividades.Add(new ActividadRecienteDto
                    {
                        Fecha = fecha,
                        Hora = hora,
                        Titulo = c.Title,
                        Sponsor = c.CompanyName,
                        Estado = c.Status,
                        TipoActividad = "Cita",
                        FechaOrden = fechaOrden
                    });
                }

                if (customerService.Count > 0)
                {
                    var cs = customerService[0];
                    var (fecha, hora, fechaOrden) = FormatearFechaDesdeString(cs.EntryDate);
                    todasLasActividades.Add(new ActividadRecienteDto
                    {
                        Fecha = fecha,
                        Hora = hora,
                        Titulo = cs.Title,
                        Sponsor = cs.CompanyName,
                        Estado = "Completado",
                        TipoActividad = "AtencionCliente",
                        FechaOrden = fechaOrden
                    });
                }

                if (welcomeCampaign.Count > 0)
                {
                    var w = welcomeCampaign[0];
                    var (fecha, hora, fechaOrden) = FormatearFechaDesdeString(w.EntryDate);
                    todasLasActividades.Add(new ActividadRecienteDto
                    {
                        Fecha = fecha,
                        Hora = hora,
                        Titulo = w.Title,
                        Sponsor = w.CompanyName,
                        Estado = "Completado",
                        TipoActividad = "Bienvenida",
                        FechaOrden = fechaOrden
                    });
                }
            }

            // Ordenar por fecha descendente y aplicar límite
            var actividadesOrdenadas = todasLasActividades
                .OrderByDescending(a => a.FechaOrden ?? DateTimeOffset.MinValue)
                .Take(request.Limite)
                .ToList();

            return new ConsultarActividadRecienteResponse
            {
                Actividades = actividadesOrdenadas
            };
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar actividad reciente",
                ex,
                new Dictionary<string, string>
                {
                    { "IdCliente", request.IdCliente?.ToString() ?? "null" },
                    { "IdVendedor", request.IdVendedor?.ToString() ?? "null" },
                    { "Limite", request.Limite.ToString() },
                    { KeyMensaje, ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Formatea una fecha en string (ISO) a fecha/hora legibles y DateTimeOffset para ordenar
    /// </summary>
    private static (string Fecha, string Hora, DateTimeOffset? FechaOrden) FormatearFechaDesdeString(string? fechaStr)
    {
        if (string.IsNullOrWhiteSpace(fechaStr))
        {
            return (string.Empty, string.Empty, null);
        }

        if (!DateTimeOffset.TryParse(fechaStr, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dto))
        {
            return (string.Empty, string.Empty, null);
        }

        var fecha = dto.ToString("MMMM dd, yyyy", CulturaFecha);
        var hora = dto.ToString("hh:mm tt", CulturaHora);
        return (fecha, hora, dto);
    }

    /// <summary>
    /// Mapea una entidad de dominio de actividad a un DTO de aplicación
    /// </summary>
    private static ActividadRecienteDto MapearActividadADto(ActividadReciente actividad)
    {
        var fechaCreacion = actividad.FechaCreacion;

        var fechaFormateada = fechaCreacion?.ToString("MMMM dd, yyyy", CulturaFecha) ?? string.Empty;
        var horaFormateada = fechaCreacion?.ToString("hh:mm tt", CulturaHora) ?? string.Empty;

        var titulo = GenerarTituloActividad(actividad);
        var estadoLegible = MapearEstadoALegible(actividad.IdCatEstado);
        var idCompaniaStr = actividad.IdCompania.ToString();
        var sponsorNombre = idCompaniaStr.Length >= 8 ? $"Sponsor {idCompaniaStr.Substring(0, 8)}" : "Sponsor";

        return new ActividadRecienteDto
        {
            Fecha = fechaFormateada,
            Hora = horaFormateada,
            Titulo = titulo,
            Sponsor = sponsorNombre,
            Estado = estadoLegible,
            TipoActividad = "Venta",
            FechaOrden = fechaCreacion.HasValue ? new DateTimeOffset(fechaCreacion.Value) : null
        };
    }

    /// <summary>
    /// Genera un título descriptivo para la actividad basado en la entidad de dominio
    /// </summary>
    private static string GenerarTituloActividad(ActividadReciente actividad)
    {
        // Si el estado indica que es un pago completado
        if (actividad.IdCatEstado.Contains("COMPLETADO", StringComparison.OrdinalIgnoreCase) ||
            actividad.IdCatEstado.Contains("REALIZADO", StringComparison.OrdinalIgnoreCase))
        {
            // Determinar tipo de pago según periodicidad
            var tipoPago = actividad.IdCatPeriodicidadPago switch
            {
                var p when p.Contains("MENSUAL", StringComparison.OrdinalIgnoreCase) => "Pago mensual",
                var p when p.Contains("TRIMESTRAL", StringComparison.OrdinalIgnoreCase) => "Pago trimestral",
                var p when p.Contains("SEMESTRAL", StringComparison.OrdinalIgnoreCase) => "Pago semestral",
                var p when p.Contains("ANUAL", StringComparison.OrdinalIgnoreCase) => "Pago anual",
                _ => "Pago"
            };

            return $"{tipoPago} - Plan {actividad.IdPlan}";
        }

        // Si está pendiente
        if (actividad.IdCatEstado.Contains("PENDIENTE", StringComparison.OrdinalIgnoreCase))
        {
            return "Venta pendiente de confirmación";
        }

        // Título genérico
        return $"Venta - Plan {actividad.IdPlan}";
    }

    /// <summary>
    /// Mapea el código de estado a un texto legible
    /// </summary>
    private static string MapearEstadoALegible(string idCatEstado)
    {
        if (string.IsNullOrWhiteSpace(idCatEstado))
        {
            return "Pendiente";
        }

        // Normalizar el estado
        var estadoUpper = idCatEstado.ToUpperInvariant();

        if (estadoUpper.Contains("COMPLETADO") || estadoUpper.Contains("REALIZADO") || estadoUpper.Contains("FINALIZADO"))
        {
            return "Completado";
        }

        if (estadoUpper.Contains("PENDIENTE") || estadoUpper.Contains("EN_PROCESO"))
        {
            return "Pendiente";
        }

        if (estadoUpper.Contains("CANCELADO") || estadoUpper.Contains("ANULADO"))
        {
            return "Cancelado";
        }

        // Retornar el estado original si no coincide con ningún patrón conocido
        return idCatEstado;
    }
}
