using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.CadenaResponsabilidad;

/// <summary>
/// Eslabón de la cadena de responsabilidad para construir la tabla de incentivos por agencia.
/// El caso de uso ejecuta los manejadores en orden ascendente de <see cref="Orden"/>.
/// </summary>
public interface IIncentivosPorAgenciaTablaManejador
{
    /// <summary>
    /// Prioridad de ejecución respecto a otros manejadores (menor se ejecuta antes).
    /// </summary>
    int Orden { get; }

    /// <summary>
    /// Procesa el contexto (por ejemplo genera filas, enriquece datos o agrega totales).
    /// </summary>
    /// <param name="contexto">Contexto con solicitud y lista de filas.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    Task ManejarAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        CancellationToken cancellationToken = default);
}
