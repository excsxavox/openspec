using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Stub del cliente gRPC de Usuarios cuando no está configurada la URL.
/// Permite que la API de Reportes arranque; las exportaciones con sponsor no obtendrán nombre/logo por gRPC.
/// </summary>
public class UsuariosGrpcClientStub : IUsuariosGrpcClient
{
    /// <inheritdoc />
    public Task<(int? IdAffinity, bool Encontrado, string? NombreCompania, string? LogoUrl, string? NombreCarpetaBlob, Guid? IdTenant)> ObtenerIdAffinityPorCompaniaAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<(int?, bool, string?, string?, string?, Guid?)>((null, false, null, null, null, null));
    }

    /// <inheritdoc />
    public Task<(bool Exito, string? Mensaje)> ActualizarNombreCarpetaBlobPorIdTenantAsync(
        Guid idTenant,
        string nombreCarpetaBlob,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<(bool, string?)>((false, null));
    }

    /// <inheritdoc />
    public Task<(bool Encontrado, string? NombreCompania, string? LogoUrl, Guid? IdTenant)> ObtenerLogoUrlPorIdAffinityAsync(
        int idAffinity,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<(bool, string?, string?, Guid?)>((false, null, null, null));
    }

    /// <inheritdoc />
    public Task<LugarRespuestaDto> ObtenerLugarPorIdAsync(Guid idLugar, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Cliente gRPC Usuarios no configurado (gRPC:UsuariosUrl). No se puede obtener lugar por ID.");
    }

    /// <inheritdoc />
    public Task<LugarRespuestaDto?> ObtenerLugarPorIdAffinityCompletoAsync(int idAffinity, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<LugarRespuestaDto?>(null);
    }

    /// <inheritdoc />
    public Task<ZonaRespuestaDto> ObtenerZonaPorIdAsync(Guid idZona, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Cliente gRPC Usuarios no configurado (gRPC:UsuariosUrl). No se puede obtener zona por ID.");
    }

    /// <inheritdoc />
    public Task<string?> ObtenerNombreUsuarioPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<string?>(null);
    }

    /// <inheritdoc />
    public Task<string?> ObtenerNombreUsuarioPorIdAsync(Guid idUsuario, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<string?>(null);
    }

    /// <inheritdoc />
    public Task<string?> ObtenerNombreLugarPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<string?>(null);
    }

    /// <inheritdoc />
    public Task<string?> ObtenerNombreZonaPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<string?>(null);
    }

    /// <inheritdoc />
    public Task<ContextoZonaUsuarioDto> ObtenerContextoZonaUsuarioAsync(Guid idUsuario, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Cliente gRPC Usuarios no configurado (gRPC:UsuariosUrl). No se puede obtener contexto de zona del usuario.");
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<Guid>> ObtenerIdsLugaresIncluyendoHijosAsync(
        Guid idLugar,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<Guid>>(Array.Empty<Guid>());
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<Guid>> FiltrarUsuariosPorCompaniaYZonificacionAsync(
        Guid idTenant,
        IReadOnlyList<Guid> idLugares,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<Guid>>(Array.Empty<Guid>());
    }
}
