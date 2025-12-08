using SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Entidades;

namespace SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Repositorios;

/// <summary>
/// Repositorio para gestionar intentos incorrectos de autenticación.
/// </summary>
public interface IIntentoIncorrectoRepositorio
{
    /// <summary>
    /// Registra un intento incorrecto de autenticación.
    /// </summary>
    Task<IntentoIncorrecto> CrearAsync(IntentoIncorrecto intento);

    /// <summary>
    /// Obtiene todos los intentos incorrectos de un usuario en las últimas N horas.
    /// </summary>
    Task<List<IntentoIncorrecto>> ObtenerPorUsuarioYPeriodoAsync(Guid idUsuario, int horas);

    /// <summary>
    /// Obtiene el conteo de intentos incorrectos de un usuario en las últimas N horas.
    /// </summary>
    Task<int> ContarPorUsuarioYPeriodoAsync(Guid idUsuario, int horas);

    /// <summary>
    /// Obtiene todos los intentos incorrectos desde una IP en las últimas N horas.
    /// </summary>
    Task<List<IntentoIncorrecto>> ObtenerPorIpYPeriodoAsync(string ipAddress, int horas);

    /// <summary>
    /// Elimina intentos incorrectos antiguos (limpieza).
    /// </summary>
    Task EliminarAntiguosAsync(int diasAntiguedad);
}
