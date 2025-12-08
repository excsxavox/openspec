namespace Compartido.Dominio.Eventos;

/// <summary>
/// Clase base para todos los eventos de dominio
/// </summary>
public abstract class EventoDominio
{
    public Guid Id { get; }
    public DateTime FechaOcurrencia { get; }

    protected EventoDominio()
    {
        Id = Guid.NewGuid();
        FechaOcurrencia = DateTime.UtcNow;
    }
}

