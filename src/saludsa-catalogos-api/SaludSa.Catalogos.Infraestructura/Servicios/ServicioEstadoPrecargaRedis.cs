using System.Globalization;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

namespace SaludSa.Catalogos.Infraestructura.Servicios;

/// <summary>
/// Implementación del estado de precarga usando Redis como fuente de verdad.
/// Todos los pods comparten el mismo estado; el readiness lee desde Redis.
/// </summary>
public class ServicioEstadoPrecargaRedis : IServicioEstadoPrecarga
{
    private const string ClaveRedisEstadoPrecarga = "affinity:precarga:estado";
    private static readonly TimeSpan TtlEstadoPrecarga = TimeSpan.FromHours(25);

    private readonly IServicioCache _cache;

    /// <summary>
    /// Constructor del adaptador de estado de precarga en Redis.
    /// </summary>
    public ServicioEstadoPrecargaRedis(IServicioCache cache)
    {
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    /// <inheritdoc />
    /// <remarks>En la implementación Redis el estado se consulta vía ObtenerEstadoParaReadinessAsync.</remarks>
    public bool PrecargaCompletada => false;

    /// <inheritdoc />
    /// <remarks>En la implementación Redis la fecha se consulta vía ObtenerEstadoParaReadinessAsync.</remarks>
    public DateTime? FechaPrecarga => null;

    /// <inheritdoc />
    public void MarcarCompletada()
    {
        var estado = new PrecargaEstadoDto
        {
            UltimaEjecucionUtc = DateTime.UtcNow.ToString("o"),
            Exito = true
        };
        _cache.GuardarAsync(ClaveRedisEstadoPrecarga, estado, TtlEstadoPrecarga).GetAwaiter().GetResult();
    }

    /// <inheritdoc />
    public async Task<(bool listo, DateTime? fechaPrecarga)> ObtenerEstadoParaReadinessAsync(CancellationToken cancellationToken = default)
    {
        var estado = await _cache.ObtenerAsync<PrecargaEstadoDto>(ClaveRedisEstadoPrecarga, cancellationToken).ConfigureAwait(false);
        if (estado == null || !estado.Exito)
            return (false, null);

        if (string.IsNullOrWhiteSpace(estado.UltimaEjecucionUtc))
            return (false, null);

        if (!DateTime.TryParse(estado.UltimaEjecucionUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var fecha))
            return (false, null);

        return (true, fecha);
    }
}
