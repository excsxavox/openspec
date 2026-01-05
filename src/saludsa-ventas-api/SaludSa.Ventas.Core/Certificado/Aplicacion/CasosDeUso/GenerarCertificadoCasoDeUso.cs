using System.Reflection;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para generar certificados con datos reales
/// </summary>
public class GenerarCertificadoCasoDeUso : IGenerarCertificadoCasoDeUso
{
    private readonly IServicioAffinityApi _servicioAffinityApi;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GenerarCertificadoCasoDeUso> _logger;

    public GenerarCertificadoCasoDeUso(
        IServicioAffinityApi servicioAffinityApi,
        IServicioCatalogos servicioCatalogos,
        IConfiguration configuration,
        ILogger<GenerarCertificadoCasoDeUso> logger)
    {
        _servicioAffinityApi = servicioAffinityApi;
        _servicioCatalogos = servicioCatalogos;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<Resultado<GenerarCertificadoResponse>> EjecutarAsync(
        GenerarCertificadoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Generando certificado para cliente {Identificacion}, Plan {idPlan}, Tipo Cliente {idTipoCliente}",
                request.NumeroIdentificacion, request.idPlan, request.idTipoCliente);

            // 1. Obtener TODAS las plantillas HTML DIRECTAMENTE desde Affinity
            var resultadoPlantillasAffinity = await ObtenerPlantillasDesdeAffinityAsync(
                request.idTipoCliente,
                request.idPlan,
                request.idTipoPago,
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

            // 2.5 Si no hay HTML de coberturas en el request, obtenerlo automáticamente
            if (string.IsNullOrWhiteSpace(request.HtmlCoberturas))
            {
                _logger.LogInformation(
                    "HtmlCoberturas no proporcionado. Obteniendo automáticamente desde catálogo de planes...");

                var coberturasHtml = await ObtenerCoberturasAutomaticamenteAsync(
                    request.idPlan,
                    request.idEmpresa,
                    cancellationToken);

                // SIEMPRE establecer HtmlCoberturas (string vacío si no hay coberturas)
                // Esto asegura que [@prmCoberturas] se reemplace correctamente
                var htmlCoberturasFinal = coberturasHtml ?? string.Empty;
                request = request with { HtmlCoberturas = htmlCoberturasFinal };
                
                if (!string.IsNullOrWhiteSpace(coberturasHtml))
                {
                    _logger.LogInformation(
                        "Coberturas obtenidas automáticamente del catálogo de planes (tamaño: {Tamaño} chars)",
                        coberturasHtml.Length);
                }
                else
                {
                    _logger.LogInformation(
                        "No se encontraron coberturas. [@prmCoberturas] se reemplazará con string vacío");
                }
            }

            // 3. Procesar CADA plantilla del array
            var plantillasHtml = new List<string>();
            List<string>? variablesEncontradas = null;

            foreach (var htmlTemplate in htmlTemplates)
            {
                // Reemplazar variables dinámicamente usando el catálogo
                var htmlProcesado = ReemplazarVariablesDinamicamente(
                    htmlTemplate, 
                    catalogoVariables, 
                    request);

                // Limpiar el HTML para que se renderice correctamente en navegadores
                var htmlLimpio = LimpiarHtml(htmlProcesado);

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

            var response = new GenerarCertificadoResponse(
                PlantillasHtml: plantillasHtml,
                TotalPlantillas: plantillasHtml.Count,
                VariablesReemplazadas: variablesEncontradas?.Count ?? 0,
                VariablesEncontradas: variablesEncontradas ?? new List<string>()
            );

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

    private async Task<Resultado<List<string>>> ObtenerPlantillasDesdeAffinityAsync(
        long clientTypeId,
        long planId,
        long paymentTypeId,
        CancellationToken cancellationToken)
    {
        // Llamar DIRECTAMENTE a la API de Affinity (sin pasar por Catalogos)
        var plantillas = await _servicioAffinityApi.ObtenerPlantillasCertificadoAsync(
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

    private async Task<CatalogoCompleto?> ObtenerCatalogoVariablesAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            var catalogo = await _servicioCatalogos.ObtenerCatalogoCompletoAsync(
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

    private async Task<string?> ObtenerCoberturasAutomaticamenteAsync(
        long planId,
        long empresaId,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Obteniendo plan {PlanId} para empresa {EmpresaId} desde catálogo de planes...",
                planId, empresaId);

            // Obtener el plan desde el catálogo (Redis)
            var plan = await _servicioCatalogos.ObtenerPlanPorIdAsync(
                planId,
                empresaId,
                cancellationToken);

            if (plan == null)
            {
                _logger.LogWarning(
                    "Plan {PlanId} no encontrado en el catálogo de planes",
                    planId);
                return null;
            }

            // Si el plan tiene HTML de coberturas directamente, usarlo
            if (!string.IsNullOrWhiteSpace(plan.HtmlCoberturas))
            {
                _logger.LogInformation(
                    "Plan {PlanId} tiene coberturas como HTML directo (tamaño: {Tamaño} chars)",
                    planId, plan.HtmlCoberturas.Length);
                return plan.HtmlCoberturas;
            }

            // Si no tiene HTML pero tiene lista de coberturas, convertirla
            if (plan.Coberturas != null && plan.Coberturas.Any())
            {
                // Convertir las coberturas a HTML (formato de tabla)
                var htmlCoberturas = ConvertirCoberturasAHtml(plan.Coberturas);

                _logger.LogInformation(
                    "Coberturas convertidas a HTML desde lista. Total: {Total}",
                    plan.Coberturas.Count);

                return htmlCoberturas;
            }

            _logger.LogWarning(
                "Plan {PlanId} no tiene coberturas definidas (ni HTML ni lista)",
                planId);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error al obtener coberturas automáticamente para plan {PlanId}",
                planId);
            return null;
        }
    }

    private string ConvertirCoberturasAHtml(List<Cobertura> coberturas)
    {
        var sb = new StringBuilder();

        foreach (var cobertura in coberturas)
        {
            // Formato: <tr><td>Nombre</td><td>Límite</td><td>Asegurado</td></tr>
            sb.Append("<tr>");
            
            // Columna 1: Nombre de la cobertura
            sb.Append($"<td style=\"border: 1px solid #000; padding: 2pt; \">{cobertura.Nombre}</td>");
            
            // Columna 2: Límite
            sb.Append($"<td style=\"border: 1px solid #000; padding: 2pt; text-align: center; \">{cobertura.Limite}</td>");
            
            // Columna 3: Asegurado Cubierto (solo si existe)
            if (!string.IsNullOrWhiteSpace(cobertura.AseguradoCubierto))
            {
                sb.Append($"<td style=\"border: 1px solid #000; padding: 2pt; text-align: center; \">{cobertura.AseguradoCubierto}</td>");
            }
            
            sb.Append("</tr>\r\n\t\t");
        }

        return sb.ToString();
    }

    private string ReemplazarVariablesDinamicamente(
        string htmlTemplate, 
        CatalogoCompleto catalogo,
        GenerarCertificadoRequest datos)
    {
        var htmlProcesado = htmlTemplate;

        // Iterar por cada variable del catálogo
        foreach (var variable in catalogo.Variables.Where(v => v.EstaActiva))
        {
            var codigoVariable = variable.CodigoVariable; // ej: @prmNombres o [@prmCoberturas]
            var valorVariable = ObtenerValorDeRequest(codigoVariable, datos);

            // SIEMPRE reemplazar, incluso si el valor es null o vacío (reemplazar con string vacío)
            // Esto asegura que los placeholders no queden en el HTML final
            var valorFinal = valorVariable ?? string.Empty;
            htmlProcesado = htmlProcesado.Replace(codigoVariable, valorFinal);
            
            _logger.LogDebug(
                "Variable reemplazada: {Variable} → {Valor} (tamaño: {Tamaño} chars)",
                codigoVariable,
                string.IsNullOrWhiteSpace(valorFinal) ? "(vacío)" : valorFinal.Substring(0, Math.Min(50, valorFinal.Length)),
                valorFinal?.Length ?? 0);
        }

        return htmlProcesado;
    }

    private string ObtenerValorDeRequest(string codigoVariable, GenerarCertificadoRequest datos)
    {
        try
        {
            // Manejo especial para [@directorio]: solo reemplazar con la base URL desde configuración
            // El nombre de la imagen ya viene en la plantilla HTML (ej: <img src="[@directorio]/3_3_3.png">)
            if (codigoVariable.Equals("[@directorio]", StringComparison.OrdinalIgnoreCase))
            {
                // Obtener de configuración: CDN:BaseUrl (Key Vault: CDN--BaseUrl o appsettings.Development.json)
                var baseUrl = _configuration["CDN:BaseUrl"];
                if (!string.IsNullOrWhiteSpace(baseUrl))
                {
                    _logger.LogDebug("Usando BaseUrl desde configuración para [@directorio]: {BaseUrl}", baseUrl);
                    return baseUrl;
                }
                
                _logger.LogWarning("No se encontró BaseUrl en configuración (CDN:BaseUrl) para [@directorio]. Verificar Key Vault (CDN--BaseUrl) o appsettings.Development.json");
                // Retornar string vacío para que se reemplace el placeholder
                return string.Empty;
            }

            // Manejo especial para [@prmCoberturas]: mapear a HtmlCoberturas del request
            if (codigoVariable.Equals("[@prmCoberturas]", StringComparison.OrdinalIgnoreCase) ||
                codigoVariable.Equals("@prmCoberturas", StringComparison.OrdinalIgnoreCase))
            {
                // SIEMPRE retornar un valor (string vacío si no hay coberturas)
                // Esto asegura que el placeholder se reemplace incluso si no hay coberturas
                var htmlCoberturas = datos.HtmlCoberturas ?? string.Empty;
                
                if (!string.IsNullOrWhiteSpace(htmlCoberturas))
                {
                    _logger.LogDebug("Reemplazando [@prmCoberturas] con HTML de coberturas (tamaño: {Tamaño} chars)", htmlCoberturas.Length);
                }
                else
                {
                    _logger.LogDebug("Reemplazando [@prmCoberturas] con string vacío (no hay coberturas)");
                }
                
                return htmlCoberturas;
            }

            // Limpiar el código de la variable para obtener el nombre de la propiedad
            // [@prmNombresCompletos] → NombresCompletos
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

            _logger.LogDebug("No se encontró mapeo para variable: {Variable} (limpio: {NombreLimpio}). Se reemplazará con string vacío.", 
                codigoVariable, nombreLimpio);
            // Retornar string vacío en lugar de null para que siempre se reemplace el placeholder
            return string.Empty;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al obtener valor para variable {Variable}", codigoVariable);
            return null;
        }
    }

    private string ObtenerValorPropiedad(System.Reflection.PropertyInfo propiedad, GenerarCertificadoRequest datos)
    {
        var valor = propiedad.GetValue(datos);

        // Si el valor es null, retornar string vacío para que siempre se reemplace el placeholder
        if (valor == null)
            return string.Empty;

        // Formatear según el tipo
        return valor switch
        {
            DateTime fecha => fecha.ToString("dd/MM/yyyy"),
            decimal numero => numero.ToString("F2"),
            double numero => numero.ToString("F2"),
            float numero => numero.ToString("F2"),
            _ => valor.ToString() ?? string.Empty
        };
    }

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

    private string ConvertirHtmlABase64(string html)
    {
        var bytes = Encoding.UTF8.GetBytes(html);
        return Convert.ToBase64String(bytes);
    }
}

