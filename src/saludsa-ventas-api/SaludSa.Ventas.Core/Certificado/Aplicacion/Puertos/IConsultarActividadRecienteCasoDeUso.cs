using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Dtos.ConsultarActividadReciente;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar la actividad reciente de un cliente.
/// </summary>
public interface IConsultarActividadRecienteCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta de actividad reciente.
    /// </summary>
    /// <param name="request">Request con idCliente y límite.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con la lista de actividades recientes.</returns>
    Task<ConsultarActividadRecienteResponse> EjecutarAsync(
        ConsultarActividadRecienteRequest request,
        CancellationToken cancellationToken = default);
}
