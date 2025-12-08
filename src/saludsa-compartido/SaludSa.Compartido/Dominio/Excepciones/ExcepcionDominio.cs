namespace Compartido.Dominio.Excepciones;

/// <summary>
/// Excepción base para el dominio
/// </summary>
public abstract class ExcepcionDominio : Exception
{
    protected ExcepcionDominio(string mensaje) : base(mensaje)
    {
    }

    protected ExcepcionDominio(string mensaje, Exception innerException) : base(mensaje, innerException)
    {
    }
}

/// <summary>
/// Excepción para cuando una entidad no se encuentra
/// </summary>
public class EntidadNoEncontradaExcepcion : ExcepcionDominio
{
    public EntidadNoEncontradaExcepcion(string nombreEntidad, object id) 
        : base($"La entidad '{nombreEntidad}' con id '{id}' no fue encontrada.")
    {
    }
}

