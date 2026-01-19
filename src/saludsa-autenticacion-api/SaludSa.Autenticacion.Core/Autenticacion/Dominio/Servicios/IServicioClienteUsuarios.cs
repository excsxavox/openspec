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
