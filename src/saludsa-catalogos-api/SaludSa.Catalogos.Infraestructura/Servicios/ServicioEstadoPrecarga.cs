using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

namespace SaludSa.Catalogos.Infraestructura.Servicios;

/// <summary>
/// Implementación en memoria del estado de precarga.
/// Registrado como Singleton para compartir estado entre requests (modo legacy o pruebas).
/// </summary>
public class ServicioEstadoPrecarga : IServicioEstadoPrecarga
{
    private bool _precargaCompletada;
    private DateTime? _fechaPrecarga;
    private readonly object _lock = new();

    /// <inheritdoc />
    public bool PrecargaCompletada
    {
        get
        {
            lock (_lock)
            {
                return _precargaCompletada;
            }
        }
    }

    /// <inheritdoc />
    public DateTime? FechaPrecarga
    {
        get
        {
            lock (_lock)
            {
                return _fechaPrecarga;
            }
        }
    }

    /// <inheritdoc />
    public void MarcarCompletada()
    {
        lock (_lock)
        {
            _precargaCompletada = true;
            _fechaPrecarga = DateTime.UtcNow;
        }
    }

    /// <inheritdoc />
    public Task<(bool listo, DateTime? fechaPrecarga)> ObtenerEstadoParaReadinessAsync(CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult((_precargaCompletada, _fechaPrecarga));
        }
    }
}
