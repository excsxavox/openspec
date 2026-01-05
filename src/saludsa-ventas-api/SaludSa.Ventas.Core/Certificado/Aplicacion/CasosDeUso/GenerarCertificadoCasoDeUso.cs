using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Azure.Identity;
using Azure.Storage.Blobs;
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

            // Verificar configuración de imágenes
            var baseUrl = _configuration["CDN:BaseUrl"];
            var rutaLocal = _configuration["CDN:RutaLocal"];
            _logger.LogInformation(
                "Configuración de imágenes - BaseUrl: {BaseUrl}, RutaLocal: {RutaLocal}",
                string.IsNullOrWhiteSpace(baseUrl) ? "(vacío)" : baseUrl,
                string.IsNullOrWhiteSpace(rutaLocal) ? "(vacío)" : rutaLocal);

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

            // 2.6 Si no hay CodigoImagenPlan en el request, obtenerlo automáticamente del plan
            if (string.IsNullOrWhiteSpace(request.CodigoImagenPlan))
            {
                _logger.LogInformation(
                    "CodigoImagenPlan no proporcionado. Obteniendo automáticamente desde catálogo de planes...");

                var plan = await _servicioCatalogos.ObtenerPlanPorIdAsync(
                    request.idPlan,
                    request.idEmpresa,
                    cancellationToken);

                if (plan != null && !string.IsNullOrWhiteSpace(plan.CodigoImagen))
                {
                    request = request with { CodigoImagenPlan = plan.CodigoImagen };
                    _logger.LogInformation(
                        "Código de imagen obtenido automáticamente del catálogo de planes: {CodigoImagen}",
                        plan.CodigoImagen);
                }
                else
                {
                    _logger.LogWarning(
                        "No se pudo obtener el código de imagen del plan {PlanId}. [@imgxplan] se reemplazará con string vacío. ImageCode del plan: {ImageCode}",
                        request.idPlan, plan?.CodigoImagen ?? "null");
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

                // Asegurar que [@directorio] y [@imgxplan] estén reemplazados (pueden no estar en el catálogo)
                htmlProcesado = ReemplazarVariablesEspeciales(htmlProcesado, request);

                // Procesar todas las referencias a imágenes/iconos para asegurar URLs completas o Base64
                htmlProcesado = await ProcesarReferenciasImagenesAsync(htmlProcesado, cancellationToken);

                // Limpiar solo caracteres de escape literales, preservando el formato del HTML
                // NO hacer limpieza agresiva que pueda romper el diseño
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

            // Si el plan tiene HTML de coberturas directamente, limpiarlo para extraer solo las filas
            if (!string.IsNullOrWhiteSpace(plan.HtmlCoberturas))
            {
                _logger.LogInformation(
                    "Plan {PlanId} tiene coberturas como HTML directo (tamaño: {Tamaño} chars)",
                    planId, plan.HtmlCoberturas.Length);
                
                // Log del HTML original para debugging
                _logger.LogDebug(
                    "HTML original de coberturas (primeros 500 chars): {HtmlPreview}",
                    plan.HtmlCoberturas.Length > 500 
                        ? plan.HtmlCoberturas.Substring(0, 500) + "..." 
                        : plan.HtmlCoberturas);
                
                // Limpiar el HTML para extraer solo las filas del tbody (sin headers duplicados)
                var htmlLimpio = ExtraerFilasTablaCoberturas(plan.HtmlCoberturas);
                
                _logger.LogDebug(
                    "HTML procesado de coberturas (primeros 500 chars): {HtmlPreview}",
                    htmlLimpio.Length > 500 
                        ? htmlLimpio.Substring(0, 500) + "..." 
                        : htmlLimpio);
                
                return htmlLimpio;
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
            // Solo generar filas de datos, sin headers (el template ya tiene los headers)
            sb.Append("<tr>");
            
            // Columna 1: Nombre de la cobertura
            sb.Append($"<td style=\"border: 1px solid #000; padding: 2pt;\">{WebUtility.HtmlEncode(cobertura.Nombre)}</td>");
            
            // Columna 2: Límite
            sb.Append($"<td style=\"border: 1px solid #000; padding: 2pt; text-align: center;\">{WebUtility.HtmlEncode(cobertura.Limite)}</td>");
            
            // Columna 3: Asegurado Cubierto (solo si existe)
            if (!string.IsNullOrWhiteSpace(cobertura.AseguradoCubierto))
            {
                sb.Append($"<td style=\"border: 1px solid #000; padding: 2pt; text-align: center;\">{WebUtility.HtmlEncode(cobertura.AseguradoCubierto)}</td>");
            }
            
            sb.Append("</tr>");
        }

        return sb.ToString();
    }

    /// <summary>
    /// Extrae solo las filas del tbody de una tabla HTML completa.
    /// Si el HTML ya contiene solo filas, las retorna tal cual.
    /// Esto evita duplicar headers y problemas de formato.
    /// </summary>
    private string ExtraerFilasTablaCoberturas(string htmlCoberturas)
    {
        if (string.IsNullOrWhiteSpace(htmlCoberturas))
            return string.Empty;

        try
        {
            var htmlLimpio = htmlCoberturas.Trim();
            // PASO 1: Eliminar completamente cualquier <thead> que pueda existir
            htmlLimpio = Regex.Replace(htmlLimpio, @"<thead[^>]*>.*?</thead>", "", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            
            // PASO 2: Si contiene <tbody>, extraer SOLO su contenido
            var tbodyMatch = Regex.Match(
                htmlLimpio, 
                @"<tbody[^>]*>(.*?)</tbody>", 
                RegexOptions.Singleline | RegexOptions.IgnoreCase);
            
            if (tbodyMatch.Success)
            {
                var contenidoTbody = tbodyMatch.Groups[1].Value.Trim();
                
                // Extraer solo las filas <tr> que NO contengan <th> (headers)
                var filasTbody = Regex.Matches(
                    contenidoTbody,
                    @"<tr[^>]*>.*?</tr>",
                    RegexOptions.Singleline | RegexOptions.IgnoreCase);
                
                if (filasTbody.Count > 0)
                {
                    var sb = new StringBuilder();
                    int filasValidas = 0;
                    foreach (Match fila in filasTbody)
                    {
                        var filaHtml = fila.Value;
                        // Excluir filas que contengan headers (<th>)
                        if (!filaHtml.Contains("<th", StringComparison.OrdinalIgnoreCase))
                        {
                            sb.Append(filaHtml);
                            filasValidas++;
                        }
                    }
                    
                    if (sb.Length > 0)
                    {
                        _logger.LogInformation("Extraídas {Count} filas de datos del <tbody> (de {Total} filas encontradas)", filasValidas, filasTbody.Count);
                        return sb.ToString();
                    }
                }
                
                // Si no hay filas válidas en tbody, retornar el contenido tal cual
                return contenidoTbody;
            }

            // PASO 3: Si no tiene <tbody>, buscar todas las filas <tr> directamente
            // Ya eliminamos <thead> arriba, así que solo deberían quedar filas de datos
            var filasMatch = Regex.Matches(
                htmlLimpio,
                @"<tr[^>]*>.*?</tr>",
                RegexOptions.Singleline | RegexOptions.IgnoreCase);

            if (filasMatch.Count > 0)
            {
                var sb = new StringBuilder();
                int filasValidas = 0;
                foreach (Match match in filasMatch)
                {
                    var fila = match.Value;
                    // Excluir filas que contengan headers (<th>)
                    if (!fila.Contains("<th", StringComparison.OrdinalIgnoreCase))
                    {
                        sb.Append(fila);
                        filasValidas++;
                    }
                }
                
                if (sb.Length > 0)
                {
                    _logger.LogInformation("Extraídas {Count} filas de datos del HTML (de {Total} filas encontradas, sin thead/tbody)", filasValidas, filasMatch.Count);
                    return sb.ToString();
                }
            }

            // PASO 4: Si no tiene estructura de tabla reconocible, retornar tal cual
            _logger.LogWarning("HTML de coberturas no tiene estructura de tabla reconocible. Retornando tal cual. HTML (primeros 200 chars): {Preview}",
                htmlLimpio.Length > 200 ? htmlLimpio.Substring(0, 200) + "..." : htmlLimpio);
            return htmlLimpio;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al extraer filas de tabla de coberturas, retornando HTML original");
            return htmlCoberturas.Trim();
        }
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
            
            // Para coberturas, SIEMPRE procesar para asegurar que solo se inserten las filas (sin headers duplicados)
            if (codigoVariable.Equals("[@prmCoberturas]", StringComparison.OrdinalIgnoreCase) ||
                codigoVariable.Equals("@prmCoberturas", StringComparison.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrWhiteSpace(valorFinal))
                {
                    // SIEMPRE procesar el HTML de coberturas para extraer solo las filas
                    // Esto asegura que no se inserten headers duplicados ni estructuras de tabla completas
                    var valorProcesado = ExtraerFilasTablaCoberturas(valorFinal);
                    
                    if (valorProcesado != valorFinal)
                    {
                        _logger.LogInformation(
                            "HTML de coberturas procesado: tamaño original {Original} chars → tamaño procesado {Procesado} chars",
                            valorFinal.Length, valorProcesado.Length);
                    }
                    
                    valorFinal = valorProcesado;
                }
            }
            
            // Reemplazar la variable en el HTML
            htmlProcesado = htmlProcesado.Replace(codigoVariable, valorFinal);
        }

        return htmlProcesado;
    }

    private string ObtenerValorDeRequest(string codigoVariable, GenerarCertificadoRequest datos)
    {
        try
        {
            // Manejo especial para [@directorio]: solo reemplazar con la base URL desde configuración
            // El nombre de la imagen ya viene en la plantilla HTML (ej: <img src="[@directorio]/3_3_3.png">)
            // Las imágenes están en el contenedor "imagenes/ImagenesCertificados" del blob storage público
            // La URL completa debe venir desde Key Vault: CDN--BaseUrl = https://blnexsadev.blob.core.windows.net/imagenes/ImagenesCertificados
            if (codigoVariable.Equals("[@directorio]", StringComparison.OrdinalIgnoreCase))
            {
                // Obtener de configuración: CDN:BaseUrl (Key Vault: CDN--BaseUrl o appsettings.Development.json)
                // Formato esperado: https://blnexsadev.blob.core.windows.net/imagenes/ImagenesCertificados
                var baseUrl = _configuration["CDN:BaseUrl"];
                if (!string.IsNullOrWhiteSpace(baseUrl))
                {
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
                
                
                return htmlCoberturas;
            }

            // Manejo especial para [@imgxplan]: mapear a CodigoImagenPlan del request
            // Solo retorna el código de la imagen (sin URL base). La URL completa se construye en el HTML
            // combinando [@directorio] y [@imgxplan] (ej: <img src="[@directorio]/[@imgxplan].png">)
            if (codigoVariable.Equals("[@imgxplan]", StringComparison.OrdinalIgnoreCase) ||
                codigoVariable.Equals("@imgxplan", StringComparison.OrdinalIgnoreCase))
            {
                return datos.CodigoImagenPlan ?? string.Empty;
            }

            // Manejo especial para variables de firma: mapear a UrlFirma del request
            if (codigoVariable.Contains("firma", StringComparison.OrdinalIgnoreCase) ||
                codigoVariable.Contains("signature", StringComparison.OrdinalIgnoreCase))
            {
                return datos.UrlFirma ?? string.Empty;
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

    private string ReemplazarVariablesEspeciales(string html, GenerarCertificadoRequest request)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        // Reemplazar [@directorio] si aún no fue reemplazado
        // La URL completa debe venir desde Key Vault: CDN--BaseUrl = https://blnexsadev.blob.core.windows.net/imagenes/ImagenesCertificados
        if (html.Contains("[@directorio]", StringComparison.OrdinalIgnoreCase))
        {
            var baseUrl = _configuration["CDN:BaseUrl"];
            if (!string.IsNullOrWhiteSpace(baseUrl))
            {
                html = html.Replace("[@directorio]", baseUrl, StringComparison.OrdinalIgnoreCase);
            }
            else
            {
                _logger.LogWarning("No se encontró BaseUrl para reemplazar [@directorio]. Las imágenes pueden no funcionar.");
            }
        }

        // Reemplazar [@imgxplan] si aún no fue reemplazado
        if (html.Contains("[@imgxplan]", StringComparison.OrdinalIgnoreCase))
        {
            var codigoImagen = request.CodigoImagenPlan ?? string.Empty;
            html = html.Replace("[@imgxplan]", codigoImagen, StringComparison.OrdinalIgnoreCase);
        }

        return html;
    }

    private async Task<string> ProcesarReferenciasImagenesAsync(string html, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        try
        {
            // Obtener la base URL del blob storage desde configuración
            var baseUrl = _configuration["CDN:BaseUrl"];
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                _logger.LogWarning("No se encontró BaseUrl en configuración (CDN:BaseUrl) para procesar imágenes. Las rutas relativas no se convertirán. Verificar Key Vault (CDN--BaseUrl) o appsettings.Development.json");
                return html;
            }


            // Asegurar que la base URL termine con / (la URL completa debe venir desde Key Vault)
            if (!baseUrl.EndsWith("/"))
            {
                baseUrl = baseUrl + "/";
            }

            var htmlProcesado = html;

            // Contar cuántas imágenes hay antes de procesar
            var imgPatternCount = Regex.Matches(html, @"<img\s+[^>]*?src\s*=\s*[""'][^""']+[""'][^>]*?>", RegexOptions.IgnoreCase | RegexOptions.Multiline).Count;

            // Procesar todas las etiquetas <img> con src
            // Buscar patrones como: <img src="logo.png">, <img src='./iconos/logo.png'>, <img src="[@directorio]/logo.png">
            // Patrón mejorado para capturar todos los atributos correctamente, incluso si src está en el medio
            var imgPattern = @"<img\s+([^>]*?)src\s*=\s*[""']([^""']+)[""']([^>]*?)>";
            var imagenesProcesadas = 0;
            
            // Necesitamos procesar de forma asíncrona, así que usamos un bucle en lugar de Regex.Replace
            var matches = Regex.Matches(htmlProcesado, imgPattern, RegexOptions.IgnoreCase | RegexOptions.Multiline);
            var replacements = new List<(string Original, string Replacement)>();
            
            foreach (Match match in matches)
            {
                var atributosAntes = match.Groups[1].Value.Trim();
                var src = match.Groups[2].Value;
                var atributosDespues = match.Groups[3].Value.Trim();
                string? nuevaSrc = null;
                
                // Obtener todos los atributos para verificar si hay estilos CSS explícitos
                var todosLosAtributos = $"{atributosAntes} {atributosDespues}".Trim();
                var tieneEstilosExplicitos = todosLosAtributos.Contains("style=", StringComparison.OrdinalIgnoreCase) ||
                                           todosLosAtributos.Contains("width=", StringComparison.OrdinalIgnoreCase) ||
                                           todosLosAtributos.Contains("height=", StringComparison.OrdinalIgnoreCase);

                // Si ya es Base64, dejarla como está
                if (src.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                {
                    continue; // No cambiar nada
                }

                // Si es una URL HTTP (blob storage o externa), descargarla y convertirla a Base64
                // PERO: Si la imagen tiene estilos CSS explícitos (como firmas), asegurarnos de preservarlos
                if (src.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    src.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        string imagenBase64;
                        
                        // Si es blob storage, usar el método específico
                        if (src.Contains("blob.core.windows.net", StringComparison.OrdinalIgnoreCase))
                        {
                            imagenBase64 = await DescargarImagenDesdeBlobStorageAsync(src, cancellationToken);
                        }
                        else
                        {
                            // Para URLs externas (como firmas de CDN), usar método genérico
                            imagenBase64 = await DescargarImagenDesdeUrlAsync(src, cancellationToken);
                        }
                        
                        if (!string.IsNullOrWhiteSpace(imagenBase64))
                        {
                            imagenesProcesadas++;
                            nuevaSrc = imagenBase64;
                            // NO modificar atributos - preservarlos exactamente como están en el HTML original
                        }
                        else
                        {
                            _logger.LogWarning("No se pudo descargar la imagen desde URL: {Url}", src);
                            // Si no se pudo descargar, mantener la URL original para que el HTML intente cargarla
                            continue;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Error al descargar imagen desde URL: {Url}. Se mantendrá la URL original.", src);
                        // Si hay error, mantener la URL original
                        continue;
                    }
                }
                // Si contiene [@directorio], aún no fue procesado - esto no debería pasar
                else if (src.Contains("[@directorio]", StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning("Imagen contiene [@directorio] sin reemplazar: {Src}. Esto indica que ReemplazarVariablesEspeciales no funcionó correctamente.", src);
                    // Intentar reemplazar aquí como fallback
                    var baseUrlTemp = _configuration["CDN:BaseUrl"];
                    if (!string.IsNullOrWhiteSpace(baseUrlTemp))
                    {
                        // Asegurar que termine con /
                        if (!baseUrlTemp.EndsWith("/"))
                        {
                            baseUrlTemp = baseUrlTemp + "/";
                        }
                        src = src.Replace("[@directorio]", baseUrlTemp, StringComparison.OrdinalIgnoreCase);
                        nuevaSrc = src; // Intentar descargar después del reemplazo
                    }
                }
                // Si es una ruta relativa (no empieza con /), convertirla a URL completa
                else if (!src.StartsWith("/"))
                {
                    // Limpiar la ruta relativa (remover ./ o ../)
                    var rutaLimpia = src.TrimStart('.', '/');
                    nuevaSrc = baseUrl + rutaLimpia;
                    imagenesProcesadas++;
                }
                // Si empieza con /, es una ruta absoluta relativa al dominio
                else
                {
                    var rutaAbsoluta = src.TrimStart('/');
                    nuevaSrc = baseUrl + rutaAbsoluta;
                    imagenesProcesadas++;
                }

                // Si tenemos una nueva fuente (URL después de conversión), intentar descargarla y convertirla a Base64
                if (!string.IsNullOrWhiteSpace(nuevaSrc) && 
                    (nuevaSrc.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                     nuevaSrc.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
                {
                    try
                    {
                        string imagenBase64;
                        
                        // Si es blob storage, usar el método específico
                        if (nuevaSrc.Contains("blob.core.windows.net", StringComparison.OrdinalIgnoreCase))
                        {
                            imagenBase64 = await DescargarImagenDesdeBlobStorageAsync(nuevaSrc, cancellationToken);
                        }
                        else
                        {
                            // Para URLs externas, usar método genérico
                            imagenBase64 = await DescargarImagenDesdeUrlAsync(nuevaSrc, cancellationToken);
                        }
                        
                        if (!string.IsNullOrWhiteSpace(imagenBase64))
                        {
                            nuevaSrc = imagenBase64;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Error al descargar imagen convertida desde URL: {Url}. Se usará la URL.", nuevaSrc);
                    }
                }

                // Aplicar el reemplazo si tenemos una nueva fuente
                // Preservar TODOS los atributos del HTML original EXACTAMENTE como están, solo cambiando el src
                if (!string.IsNullOrWhiteSpace(nuevaSrc))
                {
                    // Construir la nueva etiqueta preservando el orden y formato original de los atributos
                    var atributosAntesFinal = atributosAntes?.Trim() ?? "";
                    var atributosDespuesFinal = atributosDespues?.Trim() ?? "";
                    
                    // Si tiene estilos CSS con width/height, extraerlos y agregarlos como atributos HTML explícitos
                    // wkhtmltopdf respeta mejor los atributos HTML que los estilos CSS para imágenes Base64
                    if (tieneEstilosExplicitos)
                    {
                        var todosLosAtributosCompletos = $"{atributosAntesFinal} {atributosDespuesFinal}";
                        
                        // Extraer width del CSS si existe y no está como atributo HTML
                        if (!todosLosAtributosCompletos.Contains("width=", StringComparison.OrdinalIgnoreCase))
                        {
                            var widthMatch = Regex.Match(todosLosAtributosCompletos, @"style\s*=\s*[""'][^""']*width\s*:\s*([^;""']+)", RegexOptions.IgnoreCase);
                            if (widthMatch.Success)
                            {
                                var widthValue = widthMatch.Groups[1].Value.Trim();
                                atributosDespuesFinal = $"{atributosDespuesFinal} width=\"{widthValue}\"".Trim();
                            }
                        }
                        
                        // Extraer height del CSS si existe y no está como atributo HTML
                        if (!todosLosAtributosCompletos.Contains("height=", StringComparison.OrdinalIgnoreCase))
                        {
                            var heightMatch = Regex.Match(todosLosAtributosCompletos, @"style\s*=\s*[""'][^""']*height\s*:\s*([^;""']+)", RegexOptions.IgnoreCase);
                            if (heightMatch.Success)
                            {
                                var heightValue = heightMatch.Groups[1].Value.Trim();
                                atributosDespuesFinal = $"{atributosDespuesFinal} height=\"{heightValue}\"".Trim();
                            }
                        }
                    }
                    
                    // Construir manteniendo el formato exacto del HTML original con espacios correctos
                    string nuevaEtiqueta;
                    if (string.IsNullOrWhiteSpace(atributosAntesFinal) && string.IsNullOrWhiteSpace(atributosDespuesFinal))
                    {
                        nuevaEtiqueta = $"<img src=\"{nuevaSrc}\">";
                    }
                    else if (string.IsNullOrWhiteSpace(atributosAntesFinal))
                    {
                        nuevaEtiqueta = $"<img src=\"{nuevaSrc}\" {atributosDespuesFinal}>";
                    }
                    else if (string.IsNullOrWhiteSpace(atributosDespuesFinal))
                    {
                        nuevaEtiqueta = $"<img {atributosAntesFinal} src=\"{nuevaSrc}\">";
                    }
                    else
                    {
                        nuevaEtiqueta = $"<img {atributosAntesFinal} src=\"{nuevaSrc}\" {atributosDespuesFinal}>";
                    }
                    
                    replacements.Add((match.Value, nuevaEtiqueta));
                }
            }

            // Aplicar todos los reemplazos
            foreach (var (original, replacement) in replacements)
            {
                htmlProcesado = htmlProcesado.Replace(original, replacement);
            }


            // Procesar referencias en CSS (background-image, url(), etc.)
            // Buscar patrones como: url('logo.png'), url("./iconos/logo.png"), background-image: url('logo.png')
            var cssUrlPattern = @"url\s*\(\s*[""']?([^""'()]+)[""']?\s*\)";
            htmlProcesado = Regex.Replace(htmlProcesado, cssUrlPattern, (match) =>
            {
                var url = match.Groups[1].Value;

                // Si ya es una URL completa, dejarla como está
                if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                    url.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                {
                    return match.Value; // No cambiar nada
                }

                // Si contiene [@directorio], ya fue procesado, dejarlo como está
                if (url.Contains("[@directorio]", StringComparison.OrdinalIgnoreCase))
                {
                    return match.Value; // No cambiar nada
                }

                // Convertir ruta relativa a URL completa
                var rutaLimpia = url.TrimStart('.', '/');
                var nuevaUrl = baseUrl + rutaLimpia;
                
                return $"url('{nuevaUrl}')";
            }, RegexOptions.IgnoreCase | RegexOptions.Multiline);

            // Verificar que no queden placeholders sin reemplazar
            if (htmlProcesado.Contains("[@directorio]", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("ADVERTENCIA: El HTML procesado aún contiene [@directorio] sin reemplazar. Las imágenes pueden no funcionar.");
            }
            if (htmlProcesado.Contains("[@imgxplan]", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("ADVERTENCIA: El HTML procesado aún contiene [@imgxplan] sin reemplazar.");
            }

            return htmlProcesado;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar referencias de imágenes en HTML. Retornando HTML original.");
            return html;
        }
    }

    private async Task<string> DescargarImagenDesdeBlobStorageAsync(string urlImagen, CancellationToken cancellationToken)
    {
        try
        {
            // Parsear la URL del blob storage
            // Formato: https://{account}.blob.core.windows.net/{container}/{blob}
            if (!Uri.TryCreate(urlImagen, UriKind.Absolute, out var uri))
            {
                _logger.LogWarning("URL de imagen inválida: {Url}", urlImagen);
                return string.Empty;
            }

            var segments = uri.Segments;
            if (segments.Length < 3)
            {
                _logger.LogWarning("URL de blob storage no tiene el formato esperado: {Url}", urlImagen);
                return string.Empty;
            }

            var accountName = uri.Host.Split('.')[0];
            var containerName = segments[1].TrimEnd('/');
            var blobName = string.Join("", segments.Skip(2)).TrimStart('/');

            byte[] imageBytes;

            // Primero intentar descargar usando HttpClient (para contenedores públicos)
            try
            {
                using var httpClient = new HttpClient();
                httpClient.Timeout = TimeSpan.FromSeconds(10); // Reducir timeout para fallar más rápido
                
                var response = await httpClient.GetAsync(urlImagen, cancellationToken);
                
                // Si es 404, el blob no existe - no intentar con Managed Identity
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    _logger.LogWarning("Imagen no encontrada (404) en blob storage: {Url}. No se intentará con Managed Identity.", urlImagen);
                    return string.Empty;
                }
                
                response.EnsureSuccessStatusCode();
                
                imageBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            }
            catch (HttpRequestException httpEx) when (httpEx.Message.Contains("404") || httpEx.Message.Contains("Not Found"))
            {
                // Si es específicamente un 404, no intentar con Managed Identity
                _logger.LogWarning("Imagen no encontrada (404) en blob storage: {Url}. No se intentará con Managed Identity.", urlImagen);
                return string.Empty;
            }
            catch (HttpRequestException httpEx)
            {
                // Solo intentar con Managed Identity si NO es un 404 (puede ser un problema de autenticación)
                
                try
                {
                    var blobServiceClient = new BlobServiceClient(
                        new Uri($"https://{accountName}.blob.core.windows.net"),
                        new DefaultAzureCredential());

                    var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
                    var blobClient = containerClient.GetBlobClient(blobName);

                    // Descargar el blob con timeout más corto
                    using var memoryStream = new MemoryStream();
                    using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    cts.CancelAfter(TimeSpan.FromSeconds(10)); // Timeout de 10 segundos
                    
                    await blobClient.DownloadToAsync(memoryStream, cts.Token);
                    
                    imageBytes = memoryStream.ToArray();
                }
                catch (Exception authEx)
                {
                    _logger.LogWarning(authEx, "No se pudo descargar imagen con Managed Identity: {Url}", urlImagen);
                    return string.Empty;
                }
            }
            
            // Determinar el tipo MIME basado en la extensión
            var extension = Path.GetExtension(blobName).ToLowerInvariant();
            var mimeType = extension switch
            {
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".gif" => "image/gif",
                ".svg" => "image/svg+xml",
                ".webp" => "image/webp",
                _ => "image/png" // Por defecto PNG
            };

            // Convertir a Base64
            var base64String = Convert.ToBase64String(imageBytes);
            var dataUri = $"data:{mimeType};base64,{base64String}";

            return dataUri;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al descargar imagen desde blob storage: {Url}", urlImagen);
            return string.Empty;
        }
    }

    private async Task<string> DescargarImagenDesdeUrlAsync(string urlImagen, CancellationToken cancellationToken)
    {
        try
        {
            if (!Uri.TryCreate(urlImagen, UriKind.Absolute, out var uri))
            {
                _logger.LogWarning("URL de imagen inválida: {Url}", urlImagen);
                return string.Empty;
            }

            using var httpClient = new HttpClient();
            httpClient.Timeout = TimeSpan.FromSeconds(10);
            
            var response = await httpClient.GetAsync(urlImagen, cancellationToken);
            
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                _logger.LogWarning("Imagen no encontrada (404) en URL: {Url}", urlImagen);
                return string.Empty;
            }
            
            response.EnsureSuccessStatusCode();
            
            var imageBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            
            // Determinar el tipo MIME desde el Content-Type del response, o desde la extensión
            var contentType = response.Content.Headers.ContentType?.MediaType;
            var mimeType = contentType ?? "image/png"; // Por defecto PNG
            
            // Si no hay Content-Type, intentar determinarlo desde la extensión
            if (string.IsNullOrWhiteSpace(contentType))
            {
                var extension = Path.GetExtension(uri.AbsolutePath).ToLowerInvariant();
                mimeType = extension switch
                {
                    ".png" => "image/png",
                    ".jpg" or ".jpeg" => "image/jpeg",
                    ".gif" => "image/gif",
                    ".svg" => "image/svg+xml",
                    ".webp" => "image/webp",
                    _ => "image/png" // Por defecto PNG
                };
            }

            // Convertir a Base64
            var base64String = Convert.ToBase64String(imageBytes);
            var dataUri = $"data:{mimeType};base64,{base64String}";

            return dataUri;
        }
        catch (HttpRequestException httpEx) when (httpEx.Message.Contains("404") || httpEx.Message.Contains("Not Found"))
        {
            _logger.LogWarning("Imagen no encontrada (404) en URL: {Url}", urlImagen);
            return string.Empty;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al descargar imagen desde URL externa: {Url}", urlImagen);
            return string.Empty;
        }
    }

    private string LimpiarHtml(string html)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        // El HTML viene con secuencias de escape como TEXTO LITERAL (ej: "\r\n" = 4 caracteres)
        // Necesitamos reemplazarlos por los caracteres reales
        var htmlLimpio = html
            .Replace("\\r\\n", "\n")      // \r\n literal → salto de línea real
            .Replace("\\r", "\n")          // \r literal → salto de línea real
            .Replace("\\n", "\n")          // \n literal → salto de línea real
            .Replace("\\t", "\t")          // \t literal → tab real
            .Replace("\\\"", "\"")         // \" literal → comilla real
            .Replace("\\'", "'");          // \' literal → comilla simple real

        // NO eliminar espacios entre tags porque pueden ser importantes para el formato
        // Solo normalizar saltos de línea múltiples excesivos (más de 2 seguidos)
        htmlLimpio = Regex.Replace(htmlLimpio, @"\n{3,}", "\n\n", RegexOptions.Multiline);

        return htmlLimpio.Trim();
    }

    private string ConvertirHtmlABase64(string html)
    {
        var bytes = Encoding.UTF8.GetBytes(html);
        return Convert.ToBase64String(bytes);
    }
}

