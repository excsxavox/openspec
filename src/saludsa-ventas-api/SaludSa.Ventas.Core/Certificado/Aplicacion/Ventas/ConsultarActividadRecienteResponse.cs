using System.Collections.Generic;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Dtos.ConsultarActividadReciente;

/// <summary>
/// Response con la actividad reciente
/// </summary>
public record ConsultarActividadRecienteResponse
{
    public List<ActividadRecienteDto> Actividades { get; init; } = new();
}

/// <summary>
/// DTO que representa una actividad reciente
/// </summary>
public record ActividadRecienteDto
{
    /// <summary>
    /// Fecha formateada (ej: "Enero 12, 2026")
    /// </summary>
    public string Fecha { get; init; } = string.Empty;

    /// <summary>
    /// Hora formateada (ej: "10:00 AM")
    /// </summary>
    public string Hora { get; init; } = string.Empty;

    /// <summary>
    /// Título de la actividad (ej: "Pago mensual - Plan Oro Plus")
    /// </summary>
    public string Titulo { get; init; } = string.Empty;

    /// <summary>
    /// Nombre del sponsor/empresa
    /// </summary>
    public string Sponsor { get; init; } = string.Empty;

    /// <summary>
    /// Estado de la actividad (ej: "Completado", "Pendiente")
    /// </summary>
    public string Estado { get; init; } = string.Empty;

    /// <summary>
    /// Tipo de actividad para el timeline: Venta, Incidente, ControlCalidad, Cita, AtencionCliente, Bienvenida
    /// </summary>
    public string? TipoActividad { get; init; }

    /// <summary>
    /// Fecha/hora para ordenar (ISO 8601 o ticks); se usa internamente para ordenar por fecha descendente
    /// </summary>
    public DateTimeOffset? FechaOrden { get; init; }
}
