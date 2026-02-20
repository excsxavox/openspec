namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Puerto de servicio para procesamiento y limpieza de HTML de certificados
/// </summary>
public interface IServicioProcesamientoHtml
{
    /// <summary>
    /// Normaliza el HTML: limpia caracteres escapados y convierte variables al formato canónico @variable
    /// </summary>
    /// <param name="html">HTML crudo proveniente de Affinity</param>
    /// <returns>HTML normalizado con variables en formato @variable</returns>
    string NormalizarHtml(string html);

    /// <summary>
    /// Limpia variables que no fueron reemplazadas, eliminándolas del HTML final
    /// </summary>
    /// <param name="html">HTML con posibles variables sin reemplazar</param>
    /// <returns>HTML sin variables residuales</returns>
    string LimpiarVariablesNoReemplazadas(string html);

    /// <summary>
    /// Corrige los anchos de la tabla de firmas para evitar problemas de renderizado en PDF
    /// </summary>
    /// <param name="html">HTML con tabla de firmas</param>
    /// <returns>HTML con anchos de tabla normalizados</returns>
    string CorregirTablaFirmas(string html);
}
