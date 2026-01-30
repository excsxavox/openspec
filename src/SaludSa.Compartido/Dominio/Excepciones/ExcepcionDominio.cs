namespace SaludSa.Compartido.Dominio.Excepciones;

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

/// <summary>
/// Excepción cuando un usuario no es encontrado
/// </summary>
public class UsuarioNoEncontradoExcepcion : ExcepcionDominio
{
    public UsuarioNoEncontradoExcepcion(string correo)
        : base($"El usuario con correo '{correo}' no fue encontrado.")
    {
    }

    public UsuarioNoEncontradoExcepcion(Guid idUsuario)
        : base($"El usuario con ID '{idUsuario}' no fue encontrado.")
    {
    }
}

/// <summary>
/// Excepción cuando un usuario no existe en el tenant (validación de Entra ID)
/// </summary>
public class UsuarioNoExisteEnTenantExcepcion : ExcepcionDominio
{
    public string Correo { get; }

    public UsuarioNoExisteEnTenantExcepcion(string correo)
        : base($"El usuario con el correo '{correo}' no existe en el tenant")
    {
        Correo = correo;
    }
}

/// <summary>
/// Excepción cuando el acceso es denegado por falta de permisos
/// </summary>
public class PermisoNegadoExcepcion : ExcepcionDominio
{
    public PermisoNegadoExcepcion(string recurso, string accion)
        : base($"Permiso denegado para realizar '{accion}' en '{recurso}'.")
    {
    }
}

/// <summary>
/// Excepción cuando una validación del dominio falla
/// </summary>
public class ValidacionDominioExcepcion : ExcepcionDominio
{
    public ValidacionDominioExcepcion(string mensaje) : base(mensaje)
    {
    }
}

/// <summary>
/// Excepción cuando una entidad ya existe
/// </summary>
public class EntidadYaExisteExcepcion : ExcepcionDominio
{
    public EntidadYaExisteExcepcion(string nombreEntidad, object identificador)
        : base($"La entidad '{nombreEntidad}' con identificador '{identificador}' ya existe.")
    {
    }
}

/// <summary>
/// Excepción cuando el usuario está bloqueado
/// </summary>
public class UsuarioBloqueadoExcepcion : ExcepcionDominio
{
    public UsuarioBloqueadoExcepcion(string mensaje) : base(mensaje)
    {
    }
}

/// <summary>
/// Excepción cuando la autenticación falla
/// </summary>
public class AutenticacionFallidaExcepcion : ExcepcionDominio
{
    public AutenticacionFallidaExcepcion(string mensaje) : base(mensaje)
    {
    }
}

