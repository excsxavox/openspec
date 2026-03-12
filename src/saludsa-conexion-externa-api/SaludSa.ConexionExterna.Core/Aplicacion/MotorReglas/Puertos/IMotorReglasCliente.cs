using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Contratos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Puertos;

/// <summary>
/// Puerto de salida para invocar al Motor de Reglas y obtener el incentivo calculado.
/// Si el Motor de Reglas externo no está configurado (BaseUrl vacía), se usa cálculo local POC.
/// </summary>
public interface IMotorReglasCliente
{
    /// <summary>
    /// Envía los parámetros y validaciones al Motor de Reglas y obtiene el incentivo.
    /// </summary>
    /// <param name="request">Solicitud con parámetros de regla y validaciones.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con el incentivo calculado.</returns>
    Task<CalcularIncentivoReglaRespuesta> CalcularAsync(
        CalcularIncentivoReglaRequest request,
        CancellationToken cancellationToken = default);
}
