namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

/// <summary>
/// Servicio cliente gRPC para comunicarse con Usuarios.Service
/// </summary>
public interface IServicioClienteUsuarios
{
    /// <summary>
    /// Obtiene un usuario por su correo electrónico
    /// </summary>
    Task<UsuarioDto?> ObtenerPorCorreoAsync(string correo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un usuario por su ID
    /// </summary>
    Task<UsuarioDto?> ObtenerPorIdAsync(Guid idUsuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el IdAffinity, IdCodigoRol, CodigoRol y NombreCompania de CompaniaNegocio por IdTenant
    /// NOTA: El parámetro idCompania es en realidad IdTenant de CompaniaNegocio
    /// </summary>
    /// <param name="idCompania">IdTenant de CompaniaNegocio (viene del claim id_compania del token)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con (IdAffinity, Encontrado, IdCodigoRol, CodigoRol, NombreCompania). Los valores serán null si no se encuentra o no tienen valor.</returns>
    Task<(int? IdAffinity, bool Encontrado, Guid? IdCodigoRol, string? CodigoRol, string? NombreCompania)> ObtenerIdAffinityPorCompaniaAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// DTO para transferencia de datos de usuario desde gRPC
/// </summary>
public record UsuarioDto(
    Guid IdUsuario,
    string Correo,
    string Nombre,
    string Apellido,
    string? NombreCompleto,
    string TipoUsuario,
    Guid? IdCompania,
    bool Activo,
    int? IdAffinity // IdAffinity del usuario (opcional)
);
