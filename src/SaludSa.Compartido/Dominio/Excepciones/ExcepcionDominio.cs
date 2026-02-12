namespace SaludSa.Compartido.Dominio.Excepciones;

/// <summary>
/// Excepción base para el dominio (nombre termina en Exception por convención Sonar S3376).
/// </summary>
public abstract class DominioException : Exception
{
    /// <summary>
    /// Inicializa una nueva instancia con el mensaje indicado.
    /// </summary>
    protected DominioException(string mensaje) : base(mensaje)
    {
    }

    /// <summary>
    /// Inicializa una nueva instancia con mensaje y excepción interna.
    /// </summary>
    protected DominioException(string mensaje, Exception innerException) : base(mensaje, innerException)
    {
    }
}

/// <summary>
/// Excepción para cuando una entidad no se encuentra
/// </summary>
public class EntidadNoEncontradaExcepcion : DominioException
{
    public EntidadNoEncontradaExcepcion(string nombreEntidad, object id) 
        : base($"La entidad '{nombreEntidad}' con id '{id}' no fue encontrada.")
    {
    }
}

/// <summary>
/// Excepción cuando un usuario no es encontrado
/// </summary>
public class UsuarioNoEncontradoExcepcion : DominioException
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
public class UsuarioNoExisteEnTenantExcepcion : DominioException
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
public class PermisoNegadoExcepcion : DominioException
{
    public PermisoNegadoExcepcion(string recurso, string accion)
        : base($"Permiso denegado para realizar '{accion}' en '{recurso}'.")
    {
    }
}

/// <summary>
/// Excepción cuando una validación del dominio falla
/// </summary>
public class ValidacionDominioExcepcion : DominioException
{
    public ValidacionDominioExcepcion(string mensaje) : base(mensaje)
    {
    }
}

/// <summary>
/// Excepción cuando una entidad ya existe
/// </summary>
public class EntidadYaExisteExcepcion : DominioException
{
    public EntidadYaExisteExcepcion(string nombreEntidad, object identificador)
        : base($"La entidad '{nombreEntidad}' con identificador '{identificador}' ya existe.")
    {
    }
}

/// <summary>
/// Excepción cuando el usuario está bloqueado
/// </summary>
public class UsuarioBloqueadoExcepcion : DominioException
{
    public UsuarioBloqueadoExcepcion(string mensaje) : base(mensaje)
    {
    }
}

/// <summary>
/// Excepción cuando la autenticación falla
/// </summary>
public class AutenticacionFallidaExcepcion : DominioException
{
    public AutenticacionFallidaExcepcion(string mensaje) : base(mensaje)
    {
    }
}

