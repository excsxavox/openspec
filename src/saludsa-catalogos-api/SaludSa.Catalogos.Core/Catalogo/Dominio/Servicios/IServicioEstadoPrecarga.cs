namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

/// <summary>
/// Puerto de salida para el estado de la precarga (readiness y persistencia).
/// Usado por el readiness probe de Kubernetes/Azure y por el flujo de precarga.
/// </summary>
public interface IServicioEstadoPrecarga
{
    /// <summary>
    /// Indica si la precarga inicial ya se completó (estado en memoria o caché local).
    /// </summary>
    bool PrecargaCompletada { get; }

    /// <summary>
    /// Fecha y hora de la última precarga exitosa (estado en memoria o caché local).
    /// </summary>
    DateTime? FechaPrecarga { get; }

    /// <summary>
    /// Marca la precarga como completada (y persiste en Redis si la implementación lo soporta).
    /// </summary>
    void MarcarCompletada();

    /// <summary>
    /// Obtiene el estado para el readiness de forma asíncrona (lectura desde Redis cuando aplica).
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Listo para recibir tráfico y fecha de la última precarga exitosa.</returns>
    Task<(bool listo, DateTime? fechaPrecarga)> ObtenerEstadoParaReadinessAsync(CancellationToken cancellationToken = default);
}
