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
    /// Aplica marca de agua al HTML solo si es una reimpresión del certificado.
    /// La primera generación (tanto desde /generar como /generar-desde-venta) va sin marca de agua.
    /// Las reimpresiones posteriores llevan marca de agua indicando que es copia.
    /// </summary>
    /// <param name="html">HTML del certificado</param>
    /// <param name="esReimpresion">True si el certificado ya fue generado previamente</param>
    /// <param name="urlMarcaAgua">URL de la imagen de marca de agua</param>
    /// <returns>HTML con marca de agua aplicada si es reimpresión</returns>
    string AplicarMarcaAguaSiCorresponde(string html, bool esReimpresion, string urlMarcaAgua);
}
