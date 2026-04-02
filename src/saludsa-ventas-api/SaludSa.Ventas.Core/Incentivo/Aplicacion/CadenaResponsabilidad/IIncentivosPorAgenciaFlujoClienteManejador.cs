using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.CadenaResponsabilidad;

/// <summary>
/// Eslabón de la cadena de responsabilidad por tipo de cliente (IdAffinity) para la consulta de incentivos por agencia.
/// El caso de uso ejecuta los manejadores en orden ascendente de <see cref="Orden"/> hasta que uno devuelva <see langword="true"/>.
/// </summary>
public interface IIncentivosPorAgenciaFlujoClienteManejador
{
    /// <summary>
    /// Prioridad de ejecución respecto a otros manejadores (menor se evalúa antes).
    /// </summary>
    int Orden { get; }

    /// <summary>
    /// Si esta ruta corresponde a la solicitud, construye <see cref="ConsultaIncentivosPorAgenciaContextoConstruccion.Filas"/> y devuelve <see langword="true"/>; si no aplica, devuelve <see langword="false"/>.
    /// </summary>
    /// <param name="contexto">Contexto con solicitud y lista de filas.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns><see langword="true"/> si el eslabón procesó la consulta; <see langword="false"/> para delegar al siguiente.</returns>
    Task<bool> IntentarManejarAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        CancellationToken cancellationToken = default);
}
