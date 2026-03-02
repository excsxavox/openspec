using SaludSa.Ventas.Core.Certificado.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Respuesta de la consulta de actividad reciente del cliente.
/// </summary>
public record ConsultarActividadRecienteResponse
{
    /// <summary>
    /// Lista de actividades recientes del cliente.
    /// </summary>
    public IReadOnlyList<ActividadReciente> Actividades { get; init; } = Array.Empty<ActividadReciente>();
}
