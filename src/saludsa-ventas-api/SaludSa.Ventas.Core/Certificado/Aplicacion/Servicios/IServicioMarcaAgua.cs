namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Puerto de servicio para aplicar marca de agua y reemplazar número de certificado en el HTML
/// </summary>
public interface IServicioMarcaAgua
{
    /// <summary>
    /// Reemplaza el placeholder del número de certificado en el HTML
    /// </summary>
    /// <param name="html">HTML del certificado</param>
    /// <param name="numeroCertificado">Número de certificado a insertar</param>
    /// <returns>HTML con el número de certificado reemplazado</returns>
    string ReemplazarNumeroCertificado(string html, string? numeroCertificado);

    /// <summary>
    /// Agrega marca de agua al HTML si el estado de la venta NO es PREVENTA.
    /// Solo los certificados en estado PREVENTA van sin marca de agua.
    /// </summary>
    /// <param name="html">HTML del certificado</param>
    /// <param name="estadoVentaCodigo">Código del estado de la venta</param>
    /// <param name="urlMarcaAgua">URL de la imagen de marca de agua</param>
    /// <returns>HTML con marca de agua aplicada si corresponde</returns>
    string AplicarMarcaAguaSiCorresponde(string html, string? estadoVentaCodigo, string urlMarcaAgua);
}
