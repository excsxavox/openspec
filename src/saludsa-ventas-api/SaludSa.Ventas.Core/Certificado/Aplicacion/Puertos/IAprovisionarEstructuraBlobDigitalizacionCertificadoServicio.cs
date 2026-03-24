namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Aprovisiona en Blob la estructura virtual de digitalización cuando el negocio no tiene <c>NombreCarpetaBlob</c> configurado.
/// No debe interrumpir la generación del certificado si falla.
/// </summary>
public interface IAprovisionarEstructuraBlobDigitalizacionCertificadoServicio
{
    /// <summary>
    /// Si la venta existe y el <c>CompaniaNegocios.NombreCarpetaBlob</c> del sponsor está vacío, crea la estructura bajo <c>Digitalizacion_{nombre_sponsor}</c>.
    /// </summary>
    /// <param name="idVentas">Identificador de la venta.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    Task EjecutarSiCorrespondeAsync(Guid idVentas, CancellationToken cancellationToken = default);
}
