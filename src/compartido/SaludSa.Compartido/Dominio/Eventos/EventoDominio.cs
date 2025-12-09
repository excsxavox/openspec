namespace SaludSa.Compartido.Dominio.Eventos;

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

/// <summary>
/// Evento cuando un usuario es creado
/// </summary>
public class UsuarioCreadoEvento : EventoDominio
{
    public Guid IdUsuario { get; }
    public string Correo { get; }

    public UsuarioCreadoEvento(Guid idUsuario, string correo)
    {
        IdUsuario = idUsuario;
        Correo = correo;
    }
}

/// <summary>
/// Evento cuando un usuario es actualizado
/// </summary>
public class UsuarioActualizadoEvento : EventoDominio
{
    public Guid IdUsuario { get; }

    public UsuarioActualizadoEvento(Guid idUsuario)
    {
        IdUsuario = idUsuario;
    }
}

/// <summary>
/// Evento cuando un usuario intenta autenticarse
/// </summary>
public class IntentoAutenticacionEvento : EventoDominio
{
    public string HashCorreo { get; }
    public bool EsExitoso { get; }
    public string IpOrigen { get; }

    public IntentoAutenticacionEvento(string hashCorreo, bool esExitoso, string ipOrigen)
    {
        HashCorreo = hashCorreo;
        EsExitoso = esExitoso;
        IpOrigen = ipOrigen;
    }
}

