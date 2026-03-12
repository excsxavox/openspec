using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.Ventas.Infraestructura.Incentivos;

/// <summary>
/// Implementación stub de <see cref="IObtenerNombrePerfilPorUsuario"/> que retorna null.
/// Se usa cuando el cliente gRPC de Perfil no está configurado (ej. gRPC:PerfilUrl vacío).
/// </summary>
public class ObtenerNombrePerfilPorUsuarioStub : IObtenerNombrePerfilPorUsuario
{
    /// <inheritdoc />
    public Task<string?> ObtenerNombrePerfilAsync(Guid idUsuario, CancellationToken cancellationToken = default)
        => Task.FromResult<string?>(null);
}
