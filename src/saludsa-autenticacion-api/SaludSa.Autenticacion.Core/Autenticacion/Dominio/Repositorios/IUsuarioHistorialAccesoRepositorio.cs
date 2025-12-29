using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;

namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;

/// <summary>
/// Repositorio para gestión de historial de accesos/auditoría
/// </summary>
public interface IUsuarioHistorialAccesoRepositorio
{
    /// <summary>
    /// Registra un evento de acceso/auditoría
    /// </summary>
    Task RegistrarEventoAsync(UsuarioHistorialAcceso evento, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Obtiene el historial de accesos de un usuario
    /// </summary>
    Task<List<UsuarioHistorialAcceso>> ObtenerHistorialPorUsuarioAsync(
        Guid idUsuario, 
        int limite = 100, 
        CancellationToken cancellationToken = default);
}

