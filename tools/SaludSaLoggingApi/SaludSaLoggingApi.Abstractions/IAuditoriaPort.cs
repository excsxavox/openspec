namespace SaludSa.LoggingApi.Abstractions;

/// <summary>
/// Puerto para auditoría independiente. Permite diferentes implementaciones
/// sin acoplar el código de aplicación a una tecnología específica.
/// Este puerto está en el NuGet para que sea reutilizable por todos los microservicios.
/// </summary>
public interface IAuditoriaPort
{
    /// <summary>
    /// Registra un evento de auditoría de forma asíncrona.
    /// El evento debe heredar de AuditoriaEventoBase.
    /// </summary>
    /// <typeparam name="T">Tipo del evento que debe heredar de AuditoriaEventoBase</typeparam>
    /// <param name="evento">Evento de auditoría a registrar</param>
    /// <returns>Task que representa la operación asíncrona</returns>
    Task RegistrarEventoAsync<T>(T evento) where T : AuditoriaEventoBase;
}

