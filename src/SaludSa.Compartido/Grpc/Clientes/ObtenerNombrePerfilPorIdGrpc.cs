using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Obtiene el nombre de un perfil por su ID delegando en <see cref="IObtenerNombresPerfilesPorIds"/> (una llamada batch con un solo id).
/// </summary>
public sealed class ObtenerNombrePerfilPorIdGrpc : IObtenerNombrePerfilPorId
{
    private readonly IObtenerNombresPerfilesPorIds _obtenerNombresPerfilesPorIds;

    /// <summary>
    /// Inicializa el adaptador de un solo id sobre el cliente batch.
    /// </summary>
    /// <param name="obtenerNombresPerfilesPorIds">Cliente batch de nombres de perfil.</param>
    public ObtenerNombrePerfilPorIdGrpc(IObtenerNombresPerfilesPorIds obtenerNombresPerfilesPorIds)
    {
        _obtenerNombresPerfilesPorIds = obtenerNombresPerfilesPorIds
            ?? throw new ArgumentNullException(nameof(obtenerNombresPerfilesPorIds));
    }

    /// <inheritdoc />
    public async Task<string?> ObtenerNombrePerfilAsync(Guid idPerfil, CancellationToken cancellationToken = default)
    {
        if (idPerfil == Guid.Empty)
        {
            return null;
        }

        var mapa = await _obtenerNombresPerfilesPorIds
            .ObtenerNombresPerfilesAsync(new[] { idPerfil }, cancellationToken)
            .ConfigureAwait(false);

        return mapa.TryGetValue(idPerfil, out var nombre) ? nombre : null;
    }
}
