namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Resuelve el texto de perfil(es) para mostrar en la cabecera de exportación Excel de incentivos por puntos
/// (IDs GUID vía gRPC Perfil; tokens no GUID se conservan tal cual).
/// </summary>
public interface IResolverTextoPerfilFiltrosCabeceraIncentivosServicio
{
    /// <summary>
    /// Construye el texto legible para la fila de perfil en cabecera a partir del valor de filtros (GUIDs y/o códigos).
    /// </summary>
    /// <param name="codigoPerfil">Valor de <c>codigoPerfil</c> / <c>codigo_perfil</c> en filtros; puede listar varios separados por coma, punto y coma o barra.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Texto para mostrar; null si <paramref name="codigoPerfil"/> está vacío.</returns>
    Task<string?> ResolverTextoParaCabeceraAsync(string? codigoPerfil, CancellationToken cancellationToken = default);
}
