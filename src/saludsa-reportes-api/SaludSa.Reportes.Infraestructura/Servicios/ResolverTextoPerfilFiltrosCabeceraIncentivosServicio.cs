using System.Linq;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Resuelve GUIDs de perfil a nombres usando <see cref="IObtenerNombresPerfilesPorIds"/> (gRPC Perfil) cuando está disponible;
/// si no, usa <see cref="IObtenerNombrePerfilPorId"/> por token; si ninguno está registrado, devuelve el valor original sin fallar.
/// </summary>
public sealed class ResolverTextoPerfilFiltrosCabeceraIncentivosServicio : IResolverTextoPerfilFiltrosCabeceraIncentivosServicio
{
    private static readonly char[] SeparadoresTokensPerfil = { ',', ';', '|' };

    private readonly IObtenerNombresPerfilesPorIds? _obtenerNombresPerfilesPorIds;
    private readonly IObtenerNombrePerfilPorId? _obtenerNombrePerfilPorId;

    /// <summary>
    /// Inicializa el resolver de textos de perfil para cabecera de incentivos.
    /// </summary>
    /// <param name="obtenerNombresPerfilesPorIds">Cliente gRPC Perfil (batch); null si no hay URL de Perfil configurada.</param>
    /// <param name="obtenerNombrePerfilPorId">Cliente gRPC Perfil (un id); null si no hay URL de Perfil configurada.</param>
    public ResolverTextoPerfilFiltrosCabeceraIncentivosServicio(
        IObtenerNombresPerfilesPorIds? obtenerNombresPerfilesPorIds,
        IObtenerNombrePerfilPorId? obtenerNombrePerfilPorId)
    {
        _obtenerNombresPerfilesPorIds = obtenerNombresPerfilesPorIds;
        _obtenerNombrePerfilPorId = obtenerNombrePerfilPorId;
    }

    /// <inheritdoc />
    public async Task<string?> ResolverTextoParaCabeceraAsync(string? codigoPerfil, CancellationToken cancellationToken = default)
    {
        var tokens = ParsearTokens(codigoPerfil);
        if (tokens == null)
            return null;

        if (_obtenerNombresPerfilesPorIds != null)
            return await ResolverConBatchAsync(tokens, cancellationToken).ConfigureAwait(false);

        if (_obtenerNombrePerfilPorId == null)
            return string.Join(", ", tokens);

        return await ResolverPorTokenAsync(tokens, cancellationToken).ConfigureAwait(false);
    }

    private static List<string>? ParsearTokens(string? codigoPerfil)
    {
        if (string.IsNullOrWhiteSpace(codigoPerfil))
            return null;

        var tokens = codigoPerfil
            .Split(SeparadoresTokensPerfil, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(t => !string.IsNullOrEmpty(t))
            .ToList();

        return tokens.Count == 0 ? null : tokens;
    }

    private async Task<string> ResolverConBatchAsync(
        IReadOnlyList<string> tokens,
        CancellationToken cancellationToken)
    {
        var ids = RecolectarIdsDistintos(tokens);
        var mapa = ids.Count > 0
            ? await _obtenerNombresPerfilesPorIds!
                .ObtenerNombresPerfilesAsync(ids, cancellationToken)
                .ConfigureAwait(false)
            : new Dictionary<Guid, string?>();

        return UnirTokensConMapa(tokens, mapa);
    }

    private static List<Guid> RecolectarIdsDistintos(IReadOnlyList<string> tokens) =>
        tokens
            .Select(t => Guid.TryParse(t, out var id) ? id : (Guid?)null)
            .Where(id => id is { } g && g != Guid.Empty)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

    private static string UnirTokensConMapa(IReadOnlyList<string> tokens, IReadOnlyDictionary<Guid, string?> mapa) =>
        string.Join(
            ", ",
            tokens.Select(token =>
            {
                if (!Guid.TryParse(token, out var idPerfil))
                    return token;

                return mapa.TryGetValue(idPerfil, out var nombre) && !string.IsNullOrWhiteSpace(nombre)
                    ? nombre.Trim()
                    : token;
            }));

    private async Task<string> ResolverPorTokenAsync(
        IReadOnlyList<string> tokens,
        CancellationToken cancellationToken)
    {
        var partes = new List<string>(tokens.Count);
        foreach (var token in tokens)
        {
            if (!Guid.TryParse(token, out var idPerfil))
            {
                partes.Add(token);
                continue;
            }

            var nombre = await _obtenerNombrePerfilPorId!
                .ObtenerNombrePerfilAsync(idPerfil, cancellationToken)
                .ConfigureAwait(false);
            partes.Add(string.IsNullOrWhiteSpace(nombre) ? token : nombre.Trim());
        }

        return string.Join(", ", partes);
    }
}
