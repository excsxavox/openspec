using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Puerto de salida para llamar al motor de reglas que calcula el incentivo.
/// </summary>
public interface ICalcularIncentivoReglaCliente
{
    /// <summary>
    /// Calcula el incentivo aplicando la regla con los parámetros y validaciones indicados.
    /// </summary>
    /// <param name="solicitud">Parámetros de regla y validaciones</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con el resultado (ej. incentivo)</returns>
    Task<CalcularReglaResponse> CalcularAsync(
        CalcularReglaRequest solicitud,
        CancellationToken cancellationToken = default);
}
