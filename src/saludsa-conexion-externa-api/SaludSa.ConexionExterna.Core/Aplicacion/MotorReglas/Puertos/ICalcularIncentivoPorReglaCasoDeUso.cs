using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Contratos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Puertos;

/// <summary>
/// Puerto de entrada para calcular el incentivo aplicando la regla del Motor de Reglas.
/// </summary>
public interface ICalcularIncentivoPorReglaCasoDeUso
{
    /// <summary>
    /// Ejecuta el cálculo del incentivo enviando los parámetros al Motor de Reglas (o calculando localmente).
    /// </summary>
    /// <param name="solicitud">Solicitud con parámetros y validaciones.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con el incentivo calculado.</returns>
    Task<CalcularIncentivoReglaRespuesta> EjecutarAsync(
        CalcularIncentivoReglaRequest solicitud,
        CancellationToken cancellationToken = default);
}
