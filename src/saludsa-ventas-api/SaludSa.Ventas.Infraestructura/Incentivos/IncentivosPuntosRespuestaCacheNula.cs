using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Infraestructura.Incentivos;

/// <summary>
/// Implementación nula de caché de respuestas de incentivos por puntos (sin Redis configurado).
/// </summary>
public sealed class IncentivosPuntosRespuestaCacheNula : IIncentivosPuntosRespuestaCachePuerto
{
    /// <inheritdoc />
    public Task<string?> ObtenerCadenaAsync(string clave, CancellationToken cancellationToken = default) =>
        Task.FromResult<string?>(null);

    /// <inheritdoc />
    public Task GuardarCadenaAsync(
        string clave,
        string valorJson,
        TimeSpan tiempoDeVida,
        CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
