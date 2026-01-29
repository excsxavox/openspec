using System.Globalization;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Dtos.ConsultarActividadReciente;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar la actividad reciente de un cliente o vendedor
/// </summary>
public class ConsultarActividadRecienteCasoDeUso
{
    private readonly IServicioActividadReciente _servicio;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarActividadRecienteCasoDeUso(
        IServicioActividadReciente servicio,
        ILoggerPort loggerEventGrid)
    {
        _servicio = servicio ?? throw new ArgumentNullException(nameof(servicio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de actividad reciente
    /// </summary>
    public async Task<ConsultarActividadRecienteResponse> EjecutarAsync(
        ConsultarActividadRecienteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener actividades desde el servicio del dominio
            var actividadesDominio = await _servicio.ObtenerActividadesAsync(
                request.IdCliente,
                request.IdVendedor,
                request.Limite,
                cancellationToken);

            // Transformar entidades de dominio a DTOs de aplicación
            var actividadesDto = actividadesDominio
                .Select(a => MapearActividadADto(a))
                .ToList();

            return new ConsultarActividadRecienteResponse
            {
                Actividades = actividadesDto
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
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Mapea una entidad de dominio de actividad a un DTO de aplicación
    /// </summary>
    private static ActividadRecienteDto MapearActividadADto(ActividadReciente actividad)
    {
        var fechaCreacion = actividad.FechaCreacion;
        
        // Formatear fecha (ej: "Enero 12, 2026")
        var fechaFormateada = fechaCreacion.ToString("MMMM dd, yyyy", new CultureInfo("es-ES"));
        
        // Formatear hora (ej: "10:00 AM")
        var horaFormateada = fechaCreacion.ToString("hh:mm tt", new CultureInfo("en-US"));

        // Determinar título según el estado y tipo de venta
        var titulo = GenerarTituloActividad(actividad);

        // Determinar estado legible
        var estadoLegible = MapearEstadoALegible(actividad.IdCatEstado);

        // Obtener nombre del sponsor (por ahora usamos el ID, se puede mejorar obteniendo desde catálogo)
        var sponsorNombre = $"Sponsor {actividad.IdCompania.ToString().Substring(0, 8)}";

        return new ActividadRecienteDto
        {
            Fecha = fechaFormateada,
            Hora = horaFormateada,
            Titulo = titulo,
            Sponsor = sponsorNombre,
            Estado = estadoLegible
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
