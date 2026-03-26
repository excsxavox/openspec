namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto para obtener el prefijo virtual en Blob (sin contenedor) donde deben guardarse los PDF de certificado
/// bajo la estructura de digitalización del tenant (<c>{carpetaRaiz}/DESTINO</c>).
/// Si el negocio aún no tiene <c>NombreCarpetaBlob</c>, la implementación puede disparar el aprovisionamiento en Blob antes de resolver la ruta.
/// </summary>
public interface IResolverPrefijoRutaCertificadoBlobPuerto
{
    /// <summary>
    /// Resuelve el prefijo <c>{NombreCarpetaBlob sanitizado}/DESTINO</c> a partir de la compañía de la venta.
    /// </summary>
    /// <param name="idVentas">Identificador de la venta.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Prefijo virtual <c>{carpetaRaiz}/DESTINO</c> o <c>null</c> si no se puede resolver.</returns>
    Task<string?> ObtenerPrefijoRutaVirtualDestinoAsync(
        Guid idVentas,
        CancellationToken cancellationToken = default);
}
