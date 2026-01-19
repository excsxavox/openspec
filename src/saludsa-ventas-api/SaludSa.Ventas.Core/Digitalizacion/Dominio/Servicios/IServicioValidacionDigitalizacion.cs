namespace SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

/// <summary>
/// Servicio para validar reglas de digitalización según sponsor y perfil
/// </summary>
public interface IServicioValidacionDigitalizacion
{
    /// <summary>
    /// Valida si el módulo de digitalización está habilitado para el sponsor
    /// </summary>
    Task<(bool EsValido, string Mensaje)> ValidarModuloHabilitadoAsync(
        long idSponsor,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Valida si el perfil del usuario está autorizado para cargar archivos
    /// </summary>
    Task<(bool EsValido, string Mensaje)> ValidarPerfilUsuarioAsync(
        Guid idUsuario,
        long idSponsor,
        CancellationToken cancellationToken = default);
}

