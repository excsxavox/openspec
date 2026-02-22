using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Puerto de servicio para el reemplazo de variables en plantillas HTML de certificados.
/// Resuelve los valores de cada variable del catálogo y los sustituye en el HTML.
/// </summary>
public interface IServicioReemplazoVariables
{
    /// <summary>
    /// Reemplaza todas las variables del catálogo en el HTML con los valores del request.
    /// El HTML debe estar previamente normalizado (variables en formato @variable).
    /// </summary>
    /// <param name="html">HTML normalizado con variables en formato @variable</param>
    /// <param name="catalogo">Catálogo de variables activas</param>
    /// <param name="request">Request con los datos para el reemplazo</param>
    /// <returns>HTML con todas las variables reemplazadas por sus valores</returns>
    string ReemplazarVariables(string html, CatalogoCompleto catalogo, GenerarCertificadoRequest request);
}
