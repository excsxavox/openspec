using System.IO;
using System.Reflection;
using System.Text;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Dominio.Puertos;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para generar certificados con datos reales.
/// Consulta Affinity para obtener plantillas HTML y Catalogos para obtener las variables dinámicamente.
/// </summary>
public class GenerarCertificadoCasoDeUso
{
    private readonly IAffinityApiPort _affinityApiPort;
    private readonly ICatalogosPort _catalogosPort;
    private readonly ILogger<GenerarCertificadoCasoDeUso> _logger;

    public GenerarCertificadoCasoDeUso(
        IAffinityApiPort affinityApiPort,
        ICatalogosPort catalogosPort,
        ILogger<GenerarCertificadoCasoDeUso> logger)
    {
        _affinityApiPort = affinityApiPort;
        _catalogosPort = catalogosPort;
        _logger = logger;
    }

    public async Task<Resultado<GenerarCertificadoResponse>> EjecutarAsync(
        GenerarCertificadoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Generando certificado para cliente {Identificacion}, Plan {PlanId}, Tipo Cliente {ClientTypeId}",
                request.NumeroIdentificacion, request.PlanId, request.ClientTypeId);

            // 1. Obtener TODAS las plantillas HTML DIRECTAMENTE desde Affinity
            var resultadoPlantillasAffinity = await ObtenerPlantillasDesdeAffinityAsync(
                request.ClientTypeId,
                request.PlanId,
                request.PaymentTypeId,
                cancellationToken);

            if (!resultadoPlantillasAffinity.EsExitoso || resultadoPlantillasAffinity.Valor == null || resultadoPlantillasAffinity.Valor.Count == 0)
            {
                return Resultado<GenerarCertificadoResponse>.Fallo(
                    "No se pudieron obtener las plantillas del certificado desde Affinity");
            }

            var htmlTemplates = resultadoPlantillasAffinity.Valor;

            _logger.LogInformation(
                "Se obtuvieron {Count} plantillas desde Affinity. Procesando...",
                htmlTemplates.Count);

            // 2. Obtener catálogo de variables desde Catalogos
            var catalogoVariables = await ObtenerCatalogoVariablesAsync(cancellationToken);
            if (catalogoVariables == null)
            {
                return Resultado<GenerarCertificadoResponse>.Fallo(
                    "No se pudo obtener el catálogo de variables CERTIFICADOS");
            }

            _logger.LogInformation(
                "Catálogo CERTIFICADOS obtenido con {Count} variables",
                catalogoVariables.Variables.Count);

            // 3. Procesar CADA plantilla del array
            var plantillasHtml = new List<string>();
            List<string>? variablesEncontradas = null;

            foreach (var htmlTemplate in htmlTemplates)
            {
                // LOG: Ver los primeros 200 caracteres del HTML original
                _logger.LogWarning("🔍 HTML ORIGINAL (200 chars): {Html}", 
                    htmlTemplate.Length > 200 ? htmlTemplate.Substring(0, 200) : htmlTemplate);

                // Reemplazar variables dinámicamente usando el catálogo
                var htmlProcesado = ReemplazarVariablesDinamicamente(
                    htmlTemplate, 
                    catalogoVariables, 
                    request);

                // Limpiar el HTML para que se renderice correctamente en navegadores
                var htmlLimpio = LimpiarHtml(htmlProcesado);

                // LOG: Ver los primeros 200 caracteres del HTML limpio
                _logger.LogWarning("🔍 HTML LIMPIO (200 chars): {Html}", 
                    htmlLimpio.Length > 200 ? htmlLimpio.Substring(0, 200) : htmlLimpio);

                // 🔥 TEMPORAL: Guardar el HTML en un archivo para verificación visual
                try
                {
                    var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    var fileName = $"certificado_{plantillasHtml.Count + 1}_{timestamp}.html";
                    var filePath = Path.Combine(Path.GetTempPath(), fileName);
                    File.WriteAllText(filePath, htmlLimpio);
                    _logger.LogWarning("✅ HTML guardado en: {FilePath}", filePath);
                    _logger.LogWarning("🌐 Abre este archivo en tu navegador para verificar el renderizado");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error al guardar HTML temporal");
                }

                // Agregar el HTML limpio a la lista
                plantillasHtml.Add(htmlLimpio);

                // Solo contar variables en la primera plantilla (para el reporte)
                if (variablesEncontradas == null)
                {
                    variablesEncontradas = catalogoVariables.Variables
                        .Select(v => v.CodigoVariable)
                        .ToList();
                }
            }

            var response = new GenerarCertificadoResponse
            {
                PlantillasHtml = plantillasHtml,
                TotalPlantillas = plantillasHtml.Count,
                VariablesReemplazadas = variablesEncontradas?.Count ?? 0,
                VariablesEncontradas = variablesEncontradas ?? new List<string>()
            };

            _logger.LogInformation(
                "Certificados generados exitosamente. Total plantillas: {Total}, Variables reemplazadas: {Count}",
                response.TotalPlantillas, response.VariablesReemplazadas);

            return Resultado<GenerarCertificadoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al generar certificado");
            return Resultado<GenerarCertificadoResponse>.Fallo(
                $"Error al generar certificado: {ex.Message}");
        }
    }

    /// <summary>
    /// Obtiene todas las plantillas HTML del certificado DIRECTAMENTE desde Affinity
    /// </summary>
    private async Task<Resultado<List<string>>> ObtenerPlantillasDesdeAffinityAsync(
        int clientTypeId,
        int planId,
        int paymentTypeId,
        CancellationToken cancellationToken)
    {
        // Llamar DIRECTAMENTE a la API de Affinity (sin pasar por Catalogos)
        var plantillas = await _affinityApiPort.ObtenerPlantillasCertificadoAsync(
            clientTypeId,
            planId,
            paymentTypeId,
            cancellationToken);

        if (plantillas == null || plantillas.Count == 0)
        {
            return Resultado<List<string>>.Fallo("No se pudieron obtener las plantillas desde Affinity");
        }

        return Resultado<List<string>>.Exito(plantillas);
    }

    /// <summary>
    /// Obtiene el catálogo de variables CERTIFICADOS desde el microservicio de Catalogos
    /// </summary>
    private async Task<CatalogoCompleto?> ObtenerCatalogoVariablesAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            var catalogo = await _catalogosPort.ObtenerCatalogoCompletoAsync(
                "CERTIFICADOS",
                cancellationToken);

            if (catalogo == null || catalogo.Variables.Count == 0)
            {
                _logger.LogWarning("No se encontraron variables en el catálogo CERTIFICADOS");
                return null;
            }

            return catalogo;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener el catálogo de variables CERTIFICADOS");
            return null;
        }
    }

    /// <summary>
    /// Reemplaza las variables en el HTML dinámicamente usando el catálogo.
    /// Las variables se obtienen del catálogo y los valores del request.
    /// </summary>
    private string ReemplazarVariablesDinamicamente(
        string htmlTemplate, 
        CatalogoCompleto catalogo,
        GenerarCertificadoRequest datos)
    {
        var htmlProcesado = htmlTemplate;

        // Iterar por cada variable del catálogo
        foreach (var variable in catalogo.Variables.Where(v => v.EstaActiva))
        {
            var codigoVariable = variable.CodigoVariable; // ej: @prmNombres
            var valorVariable = ObtenerValorDeRequest(codigoVariable, datos);

            // Solo reemplazar si hay un valor
            if (!string.IsNullOrWhiteSpace(valorVariable))
            {
                htmlProcesado = htmlProcesado.Replace(codigoVariable, valorVariable);
                
                _logger.LogDebug(
                    "Variable {Variable} reemplazada con valor: {Valor}",
                    codigoVariable, valorVariable.Length > 50 ? valorVariable.Substring(0, 50) + "..." : valorVariable);
            }
        }

        return htmlProcesado;
    }

    /// <summary>
    /// Obtiene el valor de una variable desde el request según el código de la variable.
    /// Usa reflexión 100% dinámica para mapear códigos del catálogo a propiedades del request.
    /// Ejemplo: [@prmNombresCompletos] → busca propiedad "NombresCompletos"
    /// </summary>
    private string? ObtenerValorDeRequest(string codigoVariable, GenerarCertificadoRequest datos)
    {
        try
        {
            // Limpiar el código de la variable para obtener el nombre de la propiedad
            // [@prmNombresCompletos] → NombresCompletos
            // [@directorio] → DirectorioBase
            // [@imgxplan] → CodigoImagenPlan
            var nombreLimpio = codigoVariable
                .Replace("[", "")
                .Replace("]", "")
                .Replace("@prm", "")
                .Replace("@", "")
                .Trim();

            // Obtener todas las propiedades del request
            var propiedades = typeof(GenerarCertificadoRequest).GetProperties(
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);

            // 1. Buscar coincidencia exacta (case-insensitive)
            var propiedadExacta = propiedades.FirstOrDefault(p => 
                p.Name.Equals(nombreLimpio, StringComparison.OrdinalIgnoreCase));

            if (propiedadExacta != null)
            {
                return ObtenerValorPropiedad(propiedadExacta, datos);
            }

            // 2. Buscar coincidencia parcial (la propiedad contiene el nombre de la variable o viceversa)
            var propiedadParcial = propiedades.FirstOrDefault(p => 
                p.Name.Contains(nombreLimpio, StringComparison.OrdinalIgnoreCase) ||
                nombreLimpio.Contains(p.Name, StringComparison.OrdinalIgnoreCase));

            if (propiedadParcial != null)
            {
                return ObtenerValorPropiedad(propiedadParcial, datos);
            }

            // 3. Buscar por similitud: dividir por mayúsculas y comparar palabras clave
            var palabrasVariable = SepararPorMayusculas(nombreLimpio);
            var propiedadSimilar = propiedades.FirstOrDefault(p =>
            {
                var palabrasPropiedad = SepararPorMayusculas(p.Name);
                return palabrasPropiedad.Any(pp => palabrasVariable.Any(pv => 
                    pp.Equals(pv, StringComparison.OrdinalIgnoreCase)));
            });

            if (propiedadSimilar != null)
            {
                return ObtenerValorPropiedad(propiedadSimilar, datos);
            }

            _logger.LogDebug("No se encontró mapeo para variable: {Variable} (limpio: {NombreLimpio})", 
                codigoVariable, nombreLimpio);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al obtener valor para variable {Variable}", codigoVariable);
            return null;
        }
    }

    /// <summary>
    /// Obtiene el valor de una propiedad usando reflexión y formatea según el tipo
    /// </summary>
    private string? ObtenerValorPropiedad(System.Reflection.PropertyInfo propiedad, GenerarCertificadoRequest datos)
    {
        var valor = propiedad.GetValue(datos);

        if (valor == null)
            return null;

        // Formatear según el tipo
        return valor switch
        {
            DateTime fecha => fecha.ToString("dd/MM/yyyy"),
            decimal numero => numero.ToString("F2"),
            double numero => numero.ToString("F2"),
            float numero => numero.ToString("F2"),
            _ => valor.ToString()
        };
    }

    /// <summary>
    /// Separa un string en palabras basándose en mayúsculas
    /// Ejemplo: "NombresCompletos" → ["Nombres", "Completos"]
    /// </summary>
    private List<string> SepararPorMayusculas(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return new List<string>();

        var palabras = new List<string>();
        var palabraActual = new System.Text.StringBuilder();

        foreach (var caracter in texto)
        {
            if (char.IsUpper(caracter) && palabraActual.Length > 0)
            {
                palabras.Add(palabraActual.ToString());
                palabraActual.Clear();
            }
            palabraActual.Append(caracter);
        }

        if (palabraActual.Length > 0)
        {
            palabras.Add(palabraActual.ToString());
        }

        return palabras;
    }

    /// <summary>
    /// Limpia el HTML de caracteres escapados literales que vienen de Affinity.
    /// Reemplaza las secuencias de caracteres literales \r\n, \t, etc. por sus equivalentes reales.
    /// </summary>
    private string LimpiarHtml(string html)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        // El HTML viene con secuencias de escape como TEXTO LITERAL (ej: "\r\n" = 4 caracteres)
        // Necesitamos reemplazarlos por los caracteres reales
        return html
            .Replace("\\r\\n", "\n")      // \r\n literal → salto de línea real
            .Replace("\\r", "\n")          // \r literal → salto de línea real
            .Replace("\\n", "\n")          // \n literal → salto de línea real
            .Replace("\\t", "\t")          // \t literal → tab real
            .Replace("\\\"", "\"")         // \" literal → comilla real
            .Replace("\\'", "'");          // \' literal → comilla simple real
    }

    /// <summary>
    /// Convierte el HTML procesado a Base64
    /// </summary>
    private string ConvertirHtmlABase64(string html)
    {
        var bytes = Encoding.UTF8.GetBytes(html);
        return Convert.ToBase64String(bytes);
    }
}

