namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para resolver datos de catálogos necesarios durante el enriquecimiento de certificados
/// (tipo de contacto, nombre de ciudad)
/// </summary>
public interface IObtencionDatosCatalogoCertificadoServicio
{
    /// <summary>
    /// Obtiene el GUID del tipo de contacto desde el catálogo TIPO_CONTACTO
    /// </summary>
    /// <param name="codigoTipoContacto">Código del tipo de contacto (ej: "CELULAR", "TELEFONO")</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>GUID del detalle del catálogo o null si no se encuentra</returns>
    Task<Guid?> ObtenerGuidTipoContactoAsync(
        string codigoTipoContacto,
        CancellationToken cancellationToken);

    /// <summary>
    /// Obtiene el nombre descriptivo de una ciudad desde el catálogo de ciudades
    /// </summary>
    /// <param name="codigoCiudad">Código o GUID de la ciudad</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Nombre de la ciudad o null si no se encuentra</returns>
    Task<string?> ObtenerNombreCiudadAsync(
        string? codigoCiudad,
        CancellationToken cancellationToken);
}
