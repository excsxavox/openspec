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
public class EntidadNoEncontradaException : DominioException
{
    public EntidadNoEncontradaException(string nombreEntidad, object id) 
        : base($"La entidad '{nombreEntidad}' con id '{id}' no fue encontrada.")
    {
    }
}

/// <summary>
/// Excepción cuando un usuario no es encontrado
/// </summary>
public class UsuarioNoEncontradoException : DominioException
{
    public UsuarioNoEncontradoException(string correo)
        : base($"El usuario con correo '{correo}' no fue encontrado.")
    {
    }

    public UsuarioNoEncontradoException(Guid idUsuario)
        : base($"El usuario con ID '{idUsuario}' no fue encontrado.")
    {
    }
}

/// <summary>
/// Excepción cuando un usuario no existe en el tenant (validación de Entra ID)
/// </summary>
public class UsuarioNoExisteEnTenantException : DominioException
{
    public string Correo { get; }

    public UsuarioNoExisteEnTenantException(string correo)
        : base($"El usuario con el correo '{correo}' no existe en el tenant")
    {
        Correo = correo;
    }
}

/// <summary>
/// Excepción cuando el acceso es denegado por falta de permisos
/// </summary>
public class PermisoNegadoException : DominioException
{
    public PermisoNegadoException(string recurso, string accion)
        : base($"Permiso denegado para realizar '{accion}' en '{recurso}'.")
    {
    }
}

/// <summary>
/// Excepción cuando una validación del dominio falla
/// </summary>
public class ValidacionDominioException : DominioException
{
    public ValidacionDominioException(string mensaje) : base(mensaje)
    {
    }
}

/// <summary>
/// Excepción cuando una entidad ya existe
/// </summary>
public class EntidadYaExisteException : DominioException
{
    public EntidadYaExisteException(string nombreEntidad, object identificador)
        : base($"La entidad '{nombreEntidad}' con identificador '{identificador}' ya existe.")
    {
    }
}

/// <summary>
/// Excepción cuando el usuario está bloqueado
/// </summary>
public class UsuarioBloqueadoException : DominioException
{
    public UsuarioBloqueadoException(string mensaje) : base(mensaje)
    {
    }
}

/// <summary>
/// Excepción cuando la autenticación falla
/// </summary>
public class AutenticacionFallidaException : DominioException
{
    public AutenticacionFallidaException(string mensaje) : base(mensaje)
    {
    }
}

/// <summary>
/// Excepción cuando ocurre un error durante una operación (errores de infraestructura, comunicación con servicios externos, etc.)
/// </summary>
public class ErrorOperacionException : DominioException
{
    public ErrorOperacionException(string mensaje) : base(mensaje)
    {
    }

    public ErrorOperacionException(string mensaje, Exception innerException) : base(mensaje, innerException)
    {
    }
}

