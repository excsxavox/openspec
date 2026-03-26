namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para convertir códigos de catálogo a IDs de Affinity
/// </summary>
public interface IConversionCodigosAffinityServicio
{
    /// <summary>
    /// Convierte código de provincia a ID de Affinity
    /// </summary>
    Task<int?> ConvertirCodigoProvinciaAIdAffinityAsync(string codigoProvincia, CancellationToken cancellationToken = default);

    /// <summary>
    /// Convierte código de ciudad a ID de Affinity
    /// </summary>
    Task<int?> ConvertirCodigoCiudadAIdAffinityAsync(string codigoCiudad, int provinciaIdAffinity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Convierte código de género a ID de Affinity usando el catálogo maestro SQL GENEROS (CodigoAffinity), alineado con generar certificado desde venta.
    /// </summary>
    Task<int?> ConvertirCodigoGeneroAIdAffinityAsync(string codigoGenero, CancellationToken cancellationToken = default);

    /// <summary>
    /// Convierte código de tipo de cuenta a ID de Affinity
    /// </summary>
    Task<int?> ConvertirCodigoTipoCuentaAIdAffinityAsync(string? codigoTipoCuenta, CancellationToken cancellationToken = default);

    /// <summary>
    /// Convierte códigos de provincia, ciudad y género a IDs de Affinity
    /// </summary>
    Task<(int provinciaId, int ciudadId, int generoId)> ConvertirCodigosAIdsAffinityAsync(
        string codigoProvincia,
        string codigoCiudad,
        string codigoGenero,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene código de identificación desde catálogo
    /// </summary>
    Task<string?> ObtenerCodigoIdentificacionDesdeCatalogoAsync(string? tipoIdentificacion, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene código Affinity desde GUID de catálogo detalle
    /// </summary>
    Task<string?> ObtenerCodigoAffinityDesdeGuidAsync(
        Guid idCatalogoDetalles,
        string codigoCatalogo,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene ID de Affinity de provincia desde GUID
    /// </summary>
    Task<int?> ObtenerIdAffinityProvinciaDesdeGuidAsync(Guid guidProvincia, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene ID de Affinity de ciudad desde GUID
    /// </summary>
    Task<int?> ObtenerIdAffinityCiudadDesdeGuidAsync(Guid guidCiudad, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene ID de Affinity de género desde GUID
    /// </summary>
    Task<int?> ObtenerIdAffinityGeneroDesdeGuidAsync(Guid guidGenero, CancellationToken cancellationToken = default);
}
