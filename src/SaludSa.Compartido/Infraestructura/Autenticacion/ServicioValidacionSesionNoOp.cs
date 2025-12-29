using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.Compartido.Infraestructura.Autenticacion;

/// <summary>
/// Implementación de validación de sesión que NO valida (siempre retorna true).
/// Usar este servicio en microservicios que NO manejan sesiones directamente
/// y confían completamente en la validación del JWT.
/// </summary>
public class ServicioValidacionSesionNoOp : IServicioValidacionSesion
{
    /// <summary>
    /// Siempre retorna true porque este microservicio no maneja sesiones.
    /// </summary>
    public Task<bool> TieneSesionActivaAsync(Guid idUsuario, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(true);
    }

    /// <summary>
    /// Siempre retorna true porque este microservicio no maneja sesiones.
    /// </summary>
    public Task<bool> TieneSesionActivaAsync(Guid idUsuario, Guid? idSesion, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(true);
    }
}

