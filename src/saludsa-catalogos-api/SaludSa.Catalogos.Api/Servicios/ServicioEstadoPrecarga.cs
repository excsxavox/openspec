namespace SaludSa.Catalogos.Api.Servicios;

/// <summary>
/// Implementación del servicio de estado de precarga
/// Registrado como Singleton para compartir estado entre requests
/// </summary>
public class ServicioEstadoPrecarga : IServicioEstadoPrecarga
{
    private bool _precargaCompletada;
    private DateTime? _fechaPrecarga;
    private readonly object _lock = new();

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

    public void MarcarCompletada()
    {
        lock (_lock)
        {
            _precargaCompletada = true;
            _fechaPrecarga = DateTime.UtcNow;
        }
    }
}


