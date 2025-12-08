namespace SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Servicios;

/// <summary>
/// Servicio cliente gRPC para comunicarse con Usuarios.Service
/// </summary>
public interface IServicioClienteUsuarios
{
    /// <summary>
    /// Obtiene un usuario por el hash de su correo
    /// </summary>
    Task<UsuarioDto?> ObtenerPorHashCorreoAsync(string hashCorreo, CancellationToken cancellationToken = default);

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
    string HashCorreo,
    string Nombre,
    string Apellido,
    string? NombreCompleto,
    string TipoUsuario,
    Guid? IdEmpresa,
    bool Activo
);
