using System.Net;
using System.Text;
using System.Text.RegularExpressions;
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
    private readonly IServicioImagenes _servicioImagenes;
    private readonly ILogger<GenerarCertificadoCasoDeUso> _logger;

    public GenerarCertificadoCasoDeUso(
        IServicioAffinityApi servicioAffinityApi,
        IServicioCatalogos servicioCatalogos,
        IServicioImagenes servicioImagenes,
        ILogger<GenerarCertificadoCasoDeUso> logger)
    {
        _servicioAffinityApi = servicioAffinityApi;
        _servicioCatalogos = servicioCatalogos;
        _servicioImagenes = servicioImagenes;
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

            var htmlTemplates = await ObtenerPlantillasAsync(request, cancellationToken);
            if (htmlTemplates == null)
            {
                return Resultado<GenerarCertificadoResponse>.Fallo(
                    "No se pudieron obtener las plantillas del certificado desde Affinity");
            }

            var catalogoVariables = await ObtenerCatalogoVariablesAsync(cancellationToken);
            if (catalogoVariables == null)
            {
                return Resultado<GenerarCertificadoResponse>.Fallo(
                    "No se pudo obtener el catálogo de variables CERTIFICADOS");
            }

            request = await EnriquecerRequestConCoberturasAsync(request, cancellationToken);

            var (plantillasHtml, variablesEncontradas) = await ProcesarPlantillasAsync(
                htmlTemplates, catalogoVariables, request, cancellationToken);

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
            return Resultado<GenerarCertificadoResponse>.Fallo($"Error al generar certificado: {ex.Message}");
        }
    }

    #region Obtención de Datos

    private async Task<List<string>?> ObtenerPlantillasAsync(
        GenerarCertificadoRequest request,
        CancellationToken cancellationToken)
    {
        var plantillas = await _servicioAffinityApi.ObtenerPlantillasCertificadoAsync(
            request.idTipoCliente,
            request.idPlan,
            request.idTipoPago,
            cancellationToken);

        return plantillas is { Count: > 0 } ? plantillas : null;
    }

    private async Task<CatalogoCompleto?> ObtenerCatalogoVariablesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var catalogo = await _servicioCatalogos.ObtenerCatalogoCompletoAsync("CERTIFICADOS", cancellationToken);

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

    private async Task<GenerarCertificadoRequest> EnriquecerRequestConCoberturasAsync(
        GenerarCertificadoRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.HtmlCoberturas))
            return request;

        // Si idEmpresa es null, no se pueden obtener coberturas automáticamente
        if (!request.idEmpresa.HasValue)
        {
            _logger.LogWarning("idEmpresa es null, no se pueden obtener coberturas automáticamente para el plan {PlanId}", request.idPlan);
            return request with { HtmlCoberturas = string.Empty };
        }

        var coberturasHtml = await ObtenerCoberturasAutomaticamenteAsync(
            request.idPlan, request.idEmpresa.Value, cancellationToken);

        return request with { HtmlCoberturas = coberturasHtml ?? string.Empty };
    }

    private async Task<string?> ObtenerCoberturasAutomaticamenteAsync(
        long planId,
        long empresaId,
        CancellationToken cancellationToken)
    {
        try
        {
            var plan = await _servicioCatalogos.ObtenerPlanPorIdAsync(planId, empresaId, cancellationToken);
            if (plan == null)
                return null;

            if (!string.IsNullOrWhiteSpace(plan.HtmlCoberturas))
                return ExtraerFilasTablaCoberturas(plan.HtmlCoberturas);

            if (plan.Coberturas is { Count: > 0 })
                return ConvertirCoberturasAHtml(plan.Coberturas);

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener coberturas para plan {PlanId}", planId);
            return null;
        }
    }

    #endregion

    #region Procesamiento de Plantillas

    private async Task<(List<string> Plantillas, List<string>? Variables)> ProcesarPlantillasAsync(
        List<string> htmlTemplates,
        CatalogoCompleto catalogoVariables,
        GenerarCertificadoRequest request,
        CancellationToken cancellationToken)
    {
        var plantillasHtml = new List<string>();
        List<string>? variablesEncontradas = null;

        foreach (var htmlTemplate in htmlTemplates)
        {
            var htmlProcesado = await ProcesarPlantillaIndividualAsync(
                htmlTemplate, catalogoVariables, request, cancellationToken);

            plantillasHtml.Add(htmlProcesado);

            variablesEncontradas ??= catalogoVariables.Variables
                .Select(v => v.CodigoVariable)
                .ToList();
        }

        return (plantillasHtml, variablesEncontradas);
    }

    private async Task<string> ProcesarPlantillaIndividualAsync(
        string htmlTemplate,
        CatalogoCompleto catalogoVariables,
        GenerarCertificadoRequest request,
        CancellationToken cancellationToken)
    {
        // PRIMERO limpiar el HTML para que los caracteres escapados se conviertan a normales
        var htmlProcesado = LimpiarHtml(htmlTemplate);
        
        // LUEGO reemplazar variables (ahora los corchetes están sin escapar)
        htmlProcesado = ReemplazarVariablesDinamicamente(htmlProcesado, catalogoVariables, request);
        htmlProcesado = ReemplazarVariablesEspeciales(htmlProcesado, request);
        htmlProcesado = await _servicioImagenes.ProcesarImagenesEnHtmlAsync(htmlProcesado, cancellationToken);
        htmlProcesado = CorregirTablaFirmas(htmlProcesado);

        return htmlProcesado;
    }

    #endregion

    #region Reemplazo de Variables

    private string ReemplazarVariablesDinamicamente(
        string htmlTemplate, 
        CatalogoCompleto catalogo,
        GenerarCertificadoRequest datos)
    {
        var htmlProcesado = htmlTemplate;

        // CRÍTICO: Ordenar por longitud DESCENDENTE para evitar reemplazos parciales
        // Ej: [@prmTipoIdentificacion2] debe procesarse ANTES que [@prmTipoIdentificacion]
        foreach (var variable in catalogo.Variables
            .Where(v => v.EstaActiva)
            .OrderByDescending(v => v.CodigoVariable.Length))
        {
            var valorVariable = ObtenerValorDeRequest(variable.CodigoVariable, datos);
            var valorFinal = ProcesarValorVariable(variable.CodigoVariable, valorVariable);
            
            // Reemplazar variable en el formato que viene del catálogo
            htmlProcesado = htmlProcesado.Replace(variable.CodigoVariable, valorFinal);
            
            // Compatibilidad bidireccional entre formatos con y sin corchetes
            if (variable.CodigoVariable.StartsWith("[") && variable.CodigoVariable.EndsWith("]"))
            {
                // Si viene con corchetes, también buscar sin corchetes: [@prmX] → @prmX
                var codigoSinCorchetes = variable.CodigoVariable.TrimStart('[').TrimEnd(']');
                htmlProcesado = htmlProcesado.Replace(codigoSinCorchetes, valorFinal);
            }
            else
            {
                // Si viene sin corchetes, también buscar con corchetes: @prmX → [@prmX]
                var codigoConCorchetes = $"[{variable.CodigoVariable}]";
                htmlProcesado = htmlProcesado.Replace(codigoConCorchetes, valorFinal);
            }
        }

        return htmlProcesado;
    }

    private string ProcesarValorVariable(string codigoVariable, string? valor)
    {
        var valorFinal = valor ?? string.Empty;

        if (EsVariableCoberturas(codigoVariable) && !string.IsNullOrWhiteSpace(valorFinal))
        {
            valorFinal = ExtraerFilasTablaCoberturas(valorFinal);
        }

        return valorFinal;
    }

    private static bool EsVariableCoberturas(string codigoVariable)
    {
        var codigoLimpio = codigoVariable.Trim('[', ']');
        return codigoLimpio.Equals("@prmCoberturas", StringComparison.OrdinalIgnoreCase);
    }

    private string ObtenerValorDeRequest(string codigoVariable, GenerarCertificadoRequest datos)
    {
        // Mapeos especiales primero (early return)
        var valorEspecial = ObtenerValorVariableEspecial(codigoVariable, datos);
        if (valorEspecial != null)
            return valorEspecial;

        // Mapeo dinámico por reflexión
        return ObtenerValorPorReflexion(codigoVariable, datos);
    }

    private string? ObtenerValorVariableEspecial(string codigoVariable, GenerarCertificadoRequest datos)
    {
        var codigoLimpio = codigoVariable.Trim('[', ']', '@').ToLowerInvariant();
        
        // MAPEOS EXPLÍCITOS CRÍTICOS (evitar confusión por reflexión)
        
        // [@prmIdentificacion] → NÚMERO de identificación (cédula)
        if (codigoLimpio == "prmidentificacion" || codigoLimpio == "prmnumeroidentificacion")
            return datos.NumeroIdentificacion ?? string.Empty;
        
        // [@prmTipoIdentificacion] → Texto descriptivo del tipo (ej: "de la CEDULA")
        if (codigoLimpio == "prmtipoidentificacion")
            return datos.TipoIdentificacion ?? string.Empty;
        
        // [@prmTipoIdentificacion2] → Solo el tipo (ej: "CEDULA")
        if (codigoLimpio == "prmtipoidentificacion2")
            return datos.TipoIdentificacion2 ?? datos.TipoIdentificacion ?? string.Empty;
        
        // [@prmNumeroIdentificacion2] o similar → Número de identificación 2
        if (codigoLimpio == "prmnumeroidentificacion2" || codigoLimpio == "prmidentificacion2")
            return datos.NumeroIdentificacion2 ?? datos.NumeroIdentificacion ?? string.Empty;

        // [@directorio] → URL base del CDN
        if (EsVariableDirectorio(codigoVariable))
            return _servicioImagenes.ObtenerUrlBaseCdn();

        // [@prmCoberturas] → HtmlCoberturas
        if (EsVariableCoberturas(codigoVariable))
            return datos.HtmlCoberturas ?? string.Empty;

        // [@prmTipoCuenta] → TipoCuenta
        if (EsVariableTipoCuenta(codigoVariable))
            return datos.TipoCuenta ?? string.Empty;

        // [@prmNCuenta] → NumeroCuenta
        if (EsVariableNumeroCuenta(codigoVariable))
            return datos.NumeroCuenta ?? string.Empty;

        // [@prmFecha] → Fecha actual automática
        if (EsVariableFecha(codigoVariable))
            return DateTime.Now.ToString("dd/MM/yyyy");

        return null; // No es una variable especial, usar reflexión
    }

    private static bool EsVariableDirectorio(string codigo)
    {
        var codigoLimpio = codigo.Trim('[', ']');
        return codigoLimpio.Equals("@directorio", StringComparison.OrdinalIgnoreCase);
    }

    private static bool EsVariableTipoCuenta(string codigo)
    {
        var codigoLimpio = codigo.Trim('[', ']');
        return codigoLimpio.Equals("@prmTipoCuenta", StringComparison.OrdinalIgnoreCase);
    }

    private static bool EsVariableNumeroCuenta(string codigo)
    {
        var codigoLimpio = codigo.Trim('[', ']');
        return codigoLimpio.Equals("@prmNCuenta", StringComparison.OrdinalIgnoreCase);
    }

    private static bool EsVariableFecha(string codigo)
    {
        var codigoLimpio = codigo.Trim('[', ']');
        return codigoLimpio.Equals("@prmFecha", StringComparison.OrdinalIgnoreCase);
    }

    private static bool EsVariableTipoIdentificacion2(string codigo)
    {
        var codigoLimpio = codigo.Trim('[', ']');
        return codigoLimpio.Equals("@prmTipoIdentificacion2", StringComparison.OrdinalIgnoreCase);
    }

    private string ObtenerValorPorReflexion(string codigoVariable, GenerarCertificadoRequest datos)
    {
        try
        {
            var nombreLimpio = LimpiarNombreVariable(codigoVariable);
            var propiedades = typeof(GenerarCertificadoRequest).GetProperties(
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);

            // Buscar coincidencia exacta
            var propiedad = BuscarPropiedadExacta(propiedades, nombreLimpio)
                         ?? BuscarPropiedadParcial(propiedades, nombreLimpio)
                         ?? BuscarPropiedadPorPalabras(propiedades, nombreLimpio);

            return propiedad != null ? ObtenerValorPropiedad(propiedad, datos) : string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static string LimpiarNombreVariable(string codigoVariable) =>
        codigoVariable
            .Replace("[", "")
            .Replace("]", "")
            .Replace("@prm", "")
            .Replace("@", "")
            .Trim();

    private static System.Reflection.PropertyInfo? BuscarPropiedadExacta(
        System.Reflection.PropertyInfo[] propiedades,
        string nombre) =>
        propiedades.FirstOrDefault(p => p.Name.Equals(nombre, StringComparison.OrdinalIgnoreCase));

    private static System.Reflection.PropertyInfo? BuscarPropiedadParcial(
        System.Reflection.PropertyInfo[] propiedades,
        string nombre) =>
        propiedades.FirstOrDefault(p =>
            p.Name.Contains(nombre, StringComparison.OrdinalIgnoreCase) ||
            nombre.Contains(p.Name, StringComparison.OrdinalIgnoreCase));

    private System.Reflection.PropertyInfo? BuscarPropiedadPorPalabras(
        System.Reflection.PropertyInfo[] propiedades,
        string nombre)
    {
        var palabrasVariable = SepararPorMayusculas(nombre);

        return propiedades.FirstOrDefault(p =>
        {
            var palabrasPropiedad = SepararPorMayusculas(p.Name);
            return palabrasPropiedad.Any(pp =>
                palabrasVariable.Any(pv => pp.Equals(pv, StringComparison.OrdinalIgnoreCase)));
        });
    }

    private static string ObtenerValorPropiedad(
        System.Reflection.PropertyInfo propiedad,
        GenerarCertificadoRequest datos)
    {
        var valor = propiedad.GetValue(datos);
        if (valor == null)
            return string.Empty;

        return valor switch
        {
            DateTime fecha => fecha.ToString("dd/MM/yyyy"),
            decimal numero => numero.ToString("F2"),
            double numero => numero.ToString("F2"),
            float numero => numero.ToString("F2"),
            _ => valor.ToString() ?? string.Empty
        };
    }

    private static List<string> SepararPorMayusculas(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return new List<string>();

        var palabras = new List<string>();
        var palabraActual = new StringBuilder();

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
            palabras.Add(palabraActual.ToString());

        return palabras;
    }

    #endregion

    #region Variables Especiales y Limpieza

    private string ReemplazarVariablesEspeciales(string html, GenerarCertificadoRequest datos)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        // [@directorio] → URL base del CDN
        var baseUrl = _servicioImagenes.ObtenerUrlBaseCdn();
        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            html = html.Replace("[@directorio]", baseUrl, StringComparison.OrdinalIgnoreCase);
            html = html.Replace("@directorio", baseUrl, StringComparison.OrdinalIgnoreCase);
        }

        // [@prmFecha] → Fecha actual automática (SIEMPRE se reemplaza)
        var fechaActual = DateTime.Now.ToString("dd/MM/yyyy");
        html = html.Replace("[@prmFecha]", fechaActual, StringComparison.OrdinalIgnoreCase);
        html = html.Replace("@prmFecha", fechaActual, StringComparison.OrdinalIgnoreCase);

        // [@prmTipoIdentificacion2] → Versión corta del tipo de identificación
        var tipoId2 = datos.TipoIdentificacion2 ?? datos.TipoIdentificacion ?? string.Empty;
        // Usar Regex para capturar cualquier variante con o sin corchetes
        html = Regex.Replace(html, @"\[@\s*prmTipoIdentificacion2\s*\]", tipoId2, RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
        html = Regex.Replace(html, @"@prmTipoIdentificacion2", tipoId2, RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));

        return html;
    }

    private static string LimpiarHtml(string html)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        var htmlLimpio = html
            .Replace("\\r\\n", "\n")
            .Replace("\\r", "\n")
            .Replace("\\n", "\n")
            .Replace("\\t", "\t")
            .Replace("\\\"", "\"")
            .Replace("\\'", "'");

        htmlLimpio = Regex.Replace(htmlLimpio, @"\n{3,}", "\n\n", RegexOptions.Multiline, TimeSpan.FromSeconds(1));

        return htmlLimpio.Trim();
    }

    #endregion

    #region Procesamiento de Coberturas

    private static string ConvertirCoberturasAHtml(List<Cobertura> coberturas)
    {
        var sb = new StringBuilder();

        foreach (var cobertura in coberturas)
        {
            sb.Append("<tr>");
            sb.Append($"<td style=\"border: 1px solid #000; padding: 2pt;\">{WebUtility.HtmlEncode(cobertura.Nombre)}</td>");
            sb.Append($"<td style=\"border: 1px solid #000; padding: 2pt; text-align: center;\">{WebUtility.HtmlEncode(cobertura.Limite)}</td>");

            if (!string.IsNullOrWhiteSpace(cobertura.AseguradoCubierto))
            {
                sb.Append($"<td style=\"border: 1px solid #000; padding: 2pt; text-align: center;\">{WebUtility.HtmlEncode(cobertura.AseguradoCubierto)}</td>");
            }

            sb.Append("</tr>");
        }

        return sb.ToString();
    }

    private static string ExtraerFilasTablaCoberturas(string htmlCoberturas)
    {
        if (string.IsNullOrWhiteSpace(htmlCoberturas))
            return string.Empty;

        try
        {
            var htmlLimpio = EliminarThead(htmlCoberturas.Trim());
            return ExtraerFilasDelContenido(htmlLimpio);
                    }
                    catch
                    {
            return htmlCoberturas.Trim();
        }
    }

    private static string EliminarThead(string html) =>
        Regex.Replace(html, @"<thead[^>]*>.*?</thead>", "", RegexOptions.Singleline | RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));

    private static string ExtraerFilasDelContenido(string html)
    {
        // Intentar extraer del tbody primero
        var tbodyMatch = Regex.Match(html, @"<tbody[^>]*>(.*?)</tbody>",
            RegexOptions.Singleline | RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));

        var contenido = tbodyMatch.Success ? tbodyMatch.Groups[1].Value.Trim() : html;

        return ExtraerFilasSinHeaders(contenido);
    }

    private static string ExtraerFilasSinHeaders(string contenido)
    {
        var filas = Regex.Matches(contenido, @"<tr[^>]*>.*?</tr>",
            RegexOptions.Singleline | RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));

        if (filas.Count == 0)
            return contenido;

        var sb = new StringBuilder();
        foreach (Match fila in filas)
        {
            if (!fila.Value.Contains("<th", StringComparison.OrdinalIgnoreCase))
            {
                sb.Append(fila.Value);
            }
        }

        return sb.Length > 0 ? sb.ToString() : contenido;
    }

    #endregion

    #region Corrección de Tabla de Firmas

    private static string CorregirTablaFirmas(string html)
    {
        if (!ContieneTablaFirmas(html))
            return html;

        var patronTablaFirmas = @"(<table[^>]*>[\s\S]*?Seguros\s+Atlántida[\s\S]*?Asegurado[\s\S]*?</table>)";
        var matchTabla = Regex.Match(html, patronTablaFirmas, RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));

        if (!matchTabla.Success)
            return html;

        var tablaCorregida = CorregirAnchosTabla(matchTabla.Value);
        return html.Replace(matchTabla.Value, tablaCorregida);
    }

    private static bool ContieneTablaFirmas(string html) =>
        html.Contains("Seguros Atlántida", StringComparison.OrdinalIgnoreCase) &&
        html.Contains("Asegurado", StringComparison.OrdinalIgnoreCase);

    private static string CorregirAnchosTabla(string tabla)
    {
        var resultado = tabla;
        resultado = Regex.Replace(resultado, @"width:\s*15px", "width: 5%", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
        resultado = Regex.Replace(resultado, @"width:\s*25px", "width: 35%", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
        resultado = Regex.Replace(resultado, @"width:\s*24px", "width: 35%", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
        resultado = Regex.Replace(resultado, @"width:\s*13px", "width: 5%", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
        return resultado;
    }

    #endregion
}
