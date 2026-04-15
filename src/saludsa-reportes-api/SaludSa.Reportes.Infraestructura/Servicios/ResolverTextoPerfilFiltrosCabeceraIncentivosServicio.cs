using System.Globalization;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Resuelve GUIDs de perfil a nombres usando <see cref="IObtenerNombrePerfilPorId"/> (gRPC Perfil).
/// Si el cliente no está registrado, devuelve el valor original sin fallar.
/// </summary>
public sealed class ResolverTextoPerfilFiltrosCabeceraIncentivosServicio : IResolverTextoPerfilFiltrosCabeceraIncentivosServicio
{
    private static readonly char[] SeparadoresTokensPerfil = { ',', ';', '|' };

    private readonly IObtenerNombrePerfilPorId? _obtenerNombrePerfilPorId;

    /// <summary>
    /// Inicializa el resolver de textos de perfil para cabecera de incentivos.
    /// </summary>
    /// <param name="obtenerNombrePerfilPorId">Cliente gRPC Perfil; null si no hay URL de Perfil configurada.</param>
    public ResolverTextoPerfilFiltrosCabeceraIncentivosServicio(IObtenerNombrePerfilPorId? obtenerNombrePerfilPorId)
    {
        _obtenerNombrePerfilPorId = obtenerNombrePerfilPorId;
    }

    /// <inheritdoc />
    public async Task<string?> ResolverTextoParaCabeceraAsync(string? codigoPerfil, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(codigoPerfil))
            return null;

        var tokens = codigoPerfil
            .Split(SeparadoresTokensPerfil, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(t => !string.IsNullOrEmpty(t))
            .ToList();

        if (tokens.Count == 0)
            return null;

        if (_obtenerNombrePerfilPorId == null)
            return string.Join(", ", tokens);

        var salida = new List<string>(tokens.Count);
        foreach (var token in tokens)
        {
            if (Guid.TryParse(token, out var idPerfil))
            {
                var nombre = await _obtenerNombrePerfilPorId
                    .ObtenerNombrePerfilAsync(idPerfil, cancellationToken)
                    .ConfigureAwait(false);
                salida.Add(string.IsNullOrWhiteSpace(nombre) ? token : nombre.Trim());
            }
            else
            {
                salida.Add(token);
            }
        }

        return string.Join(", ", salida);
    }
}
