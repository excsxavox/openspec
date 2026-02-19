using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para generar certificados con datos reales
/// </summary>
public partial class GenerarCertificadoCasoDeUso : IGenerarCertificadoCasoDeUso
{
    private readonly IServicioAffinityApi _servicioAffinityApi;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly ICatalogoCertificadosServicio _catalogoCertificadosServicio;
    private readonly IServicioImagenes _servicioImagenes;
    private readonly ILoggerPort _loggerEventGrid;

    public GenerarCertificadoCasoDeUso(
        IServicioAffinityApi servicioAffinityApi,
        IServicioCatalogos servicioCatalogos,
        ICatalogoCertificadosServicio catalogoCertificadosServicio,
        IServicioImagenes servicioImagenes,
        ILoggerPort loggerEventGrid)
    {
        _servicioAffinityApi = servicioAffinityApi;
        _servicioCatalogos = servicioCatalogos;
        _catalogoCertificadosServicio = catalogoCertificadosServicio ?? throw new ArgumentNullException(nameof(catalogoCertificadosServicio));
        _servicioImagenes = servicioImagenes;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<Resultado<GenerarCertificadoResponse>> EjecutarAsync(
        GenerarCertificadoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var htmlTemplates = await ObtenerPlantillasAsync(request, cancellationToken);
            if (htmlTemplates == null || htmlTemplates.Count == 0)
            {
                return Resultado<GenerarCertificadoResponse>.Fallo(
                    "No se encontraron plantillas de certificado configuradas para esta venta. Por favor, contacte al administrador del sistema.");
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

            return Resultado<GenerarCertificadoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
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
            var catalogo = await _catalogoCertificadosServicio.ObtenerCatalogoAsync(cancellationToken);

            if (catalogo == null || catalogo.Variables.Count == 0)
            {
                return null;
            }

            return catalogo;
        }
        catch (Exception)
        {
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
            _loggerEventGrid.Error(
                "Error al obtener coberturas automáticamente",
                ex,
                new Dictionary<string, string>
                {
                    { "PlanId", planId.ToString() },
                    { "EmpresaId", empresaId.ToString() }
                });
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
        htmlProcesado = ReemplazarNumeroCertificado(htmlProcesado, request.NumeroCertificado);
        htmlProcesado = CorregirTablaFirmas(htmlProcesado);
        // Agregar marca de agua ANTES de procesar imágenes para que también se convierta a Base64
        htmlProcesado = AgregarMarcaAguaSiEsPreventa(htmlProcesado, request.EstadoVentaCodigo, _servicioImagenes.ObtenerUrlMarcaAgua());
        // Procesar TODAS las imágenes (incluyendo la marca de agua recién agregada) y convertirlas a Base64
        htmlProcesado = await _servicioImagenes.ProcesarImagenesEnHtmlAsync(htmlProcesado, cancellationToken);

        return htmlProcesado;
    }

    #endregion

    #region Reemplazo de Variables

    private string ReemplazarVariablesDinamicamente(
        string htmlTemplate, 
        CatalogoCompleto catalogo,
        GenerarCertificadoRequest datos)
    {
        // CRÍTICO: Ordenar por longitud DESCENDENTE para evitar reemplazos parciales
        // Ej: [@prmTipoIdentificacion2] debe procesarse ANTES que [@prmTipoIdentificacion]
        var codigosVariables = catalogo.Variables
            .Where(v => v.EstaActiva)
            .OrderByDescending(v => v.CodigoVariable.Length)
            .Select(v => v.CodigoVariable)
            .ToList();

        return codigosVariables.Aggregate(htmlTemplate, (htmlActual, codigoVariable) =>
        {
            var valorVariable = ObtenerValorDeRequest(codigoVariable, datos);
            var valorFinal = ProcesarValorVariable(codigoVariable, valorVariable);
            
            // Reemplazar variable con compatibilidad bidireccional entre formatos con y sin corchetes
            return AplicarReemplazoBidireccional(htmlActual, codigoVariable, valorFinal);
        });
    }

    private static string ProcesarValorVariable(string codigoVariable, string? valor)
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
        return ObtenerValorIdentificacion(codigoLimpio, datos)
            ?? ObtenerValorVariableSistema(codigoVariable, datos)
            ?? ObtenerValorSolicitante(codigoLimpio, datos)
            ?? ObtenerValorAsegurado(codigoLimpio, datos);
    }

    private static string? ObtenerValorIdentificacion(string codigoLimpio, GenerarCertificadoRequest datos)
    {
        if (codigoLimpio == "prmidentificacion" || codigoLimpio == "prmnumeroidentificacion")
            return datos.NumeroIdentificacion ?? string.Empty;
        
        if (codigoLimpio == "prmtipoidentificacion")
            return datos.TipoIdentificacion ?? string.Empty;
        
        if (codigoLimpio == "prmtipoidentificacion2")
            return datos.TipoIdentificacion2 ?? datos.TipoIdentificacion ?? string.Empty;
        
        if (codigoLimpio == "prmnumeroidentificacion2" || codigoLimpio == "prmidentificacion2")
            return datos.NumeroIdentificacion2 ?? datos.NumeroIdentificacion ?? string.Empty;

        return null;
    }

    private string? ObtenerValorVariableSistema(string codigoVariable, GenerarCertificadoRequest datos)
    {
        if (EsVariableDirectorio(codigoVariable))
            return _servicioImagenes.ObtenerUrlBaseCdn();

        if (EsVariableCoberturas(codigoVariable))
            return datos.HtmlCoberturas ?? string.Empty;

        if (EsVariableTipoCuenta(codigoVariable))
            return LimpiarTipoCuenta(datos.TipoCuenta ?? string.Empty);

        if (EsVariableNumeroCuenta(codigoVariable))
            return datos.NumeroCuenta ?? string.Empty;

        if (EsVariableFecha(codigoVariable))
            return DateTime.Now.ToString("dd/MM/yyyy");

        if (EsVariablePlan(codigoVariable))
            return datos.NombrePlan ?? string.Empty;

        return null;
    }

    private static string? ObtenerValorSolicitante(string codigoLimpio, GenerarCertificadoRequest datos)
    {
        if (codigoLimpio == "prmnombres" || codigoLimpio == "prmnombrescompletos" || codigoLimpio == "prmnombre" || codigoLimpio == "prmsolicitante")
            return datos.NombresCompletos ?? string.Empty;
        
        if (codigoLimpio == "prmdireccion" || codigoLimpio == "prmdireccion1" || codigoLimpio == "prmdireccionempresa" || codigoLimpio == "prmdireccionsolicitante")
            return datos.SolicitanteDireccion ?? string.Empty;
        
        // Email del solicitante (contratante) - variables específicas
        if (codigoLimpio == "prmemailsolicitante" || codigoLimpio == "prmcorreosolicitante" || codigoLimpio == "prmcorreoelectronicosolicitante")
            return datos.SolicitanteEmail ?? string.Empty;

        return null;
    }

    private static string? ObtenerValorAsegurado(string codigoLimpio, GenerarCertificadoRequest datos)
    {
        if (codigoLimpio == "prmasegurado" || codigoLimpio == "prmaseguradonombres" || codigoLimpio == "prmaseguradonombrescompletos")
            return datos.AseguradoNombresCompletos ?? string.Empty;
        
        // Email del asegurado (representante legal) - prmemail sigue siendo para asegurado
        if (codigoLimpio == "prmemail" || codigoLimpio == "prmemailasegurado" || codigoLimpio == "prmcorreoasegurado")
            return datos.AseguradoEmail ?? string.Empty;
        
        if (codigoLimpio == "prmtelefono" || codigoLimpio == "prmtelcontacto" || codigoLimpio == "prmtelefonoasegurado")
            return datos.AseguradoTelefono ?? string.Empty;
        
        if (codigoLimpio == "prmciudad" || codigoLimpio == "prmciudadasegurado")
            return datos.AseguradoCiudad ?? string.Empty;

        return null;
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

    private static bool EsVariablePlan(string codigo)
    {
        var codigoLimpio = codigo.Trim('[', ']');
        return codigoLimpio.Equals("@prmPlan", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Limpia el valor de TipoCuenta removiendo números y espacios adicionales
    /// Ejemplos: "CUENTA 14" → "CUENTA", "TRANSFERENCIA 2" → "TRANSFERENCIA", "TARJETA 5" → "TARJETA"
    /// </summary>
    private static string LimpiarTipoCuenta(string tipoCuenta)
    {
        if (string.IsNullOrWhiteSpace(tipoCuenta))
            return string.Empty;

        // Remover números usando el regex generado en tiempo de compilación
        var tipoLimpio = PatronNumeros().Replace(tipoCuenta, "")
            .Trim();

        // Remover espacios múltiples usando el regex generado en tiempo de compilación
        tipoLimpio = PatronEspaciosMultiples().Replace(tipoLimpio, " ");

        return tipoLimpio;
    }

    [GeneratedRegex(@"\d+", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex PatronNumeros();

    [GeneratedRegex(@"\s+", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex PatronEspaciosMultiples();


    private static string ObtenerValorPorReflexion(string codigoVariable, GenerarCertificadoRequest datos)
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

    private static System.Reflection.PropertyInfo? BuscarPropiedadPorPalabras(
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

    #region Número de Certificado y Marca de Agua

    private const string EstadoPreventa = "PREVENTA";

    /// <summary>
    /// Reemplaza el placeholder del número de certificado en el HTML.
    /// Busca "Nro. de Certificado: __________" y lo reemplaza con el número proporcionado.
    /// </summary>
    private static string ReemplazarNumeroCertificado(string html, string? numeroCertificado)
    {
        if (string.IsNullOrEmpty(html) || string.IsNullOrWhiteSpace(numeroCertificado))
        {
            return html;
        }

        // Patrones posibles del placeholder del número de certificado
        var patrones = new[]
        {
            "Nro. de Certificado: __________",
            "Nro. de Certificado:__________",
            "Nro de Certificado: __________",
            "Nro de Certificado:__________",
            "N° de Certificado: __________",
            "N° de Certificado:__________",
            "No. de Certificado: __________",
            "No. de Certificado:__________"
        };

        var htmlResultado = html;
        foreach (var patron in patrones.Where(p => htmlResultado.Contains(p, StringComparison.OrdinalIgnoreCase)))
        {
            htmlResultado = htmlResultado.Replace(
                patron, 
                $"Nro. de Certificado: {numeroCertificado}", 
                StringComparison.OrdinalIgnoreCase);
        }

        return htmlResultado;
    }

    /// <summary>
    /// Agrega una marca de agua al HTML si el estado de la venta es diferente de PREVENTA.
    /// La marca de agua se posiciona en el centro de cada página.
    /// Solo los certificados con estado PREVENTA NO llevan marca de agua.
    /// </summary>
    private static string AgregarMarcaAguaSiEsPreventa(string html, string? estadoVentaCodigo, string urlMarcaAgua)
    {
        if (string.IsNullOrEmpty(html))
        {
            return html;
        }

        // Si el estado ES "PREVENTA", NO agregar marca de agua
        if (!string.IsNullOrWhiteSpace(estadoVentaCodigo) && 
            estadoVentaCodigo.Equals(EstadoPreventa, StringComparison.OrdinalIgnoreCase))
        {
            return html;
        }

        // Si el estado es diferente de PREVENTA (o no viene), agregar marca de agua
        // Si no hay URL de marca de agua configurada, no agregar nada
        if (string.IsNullOrWhiteSpace(urlMarcaAgua))
        {
            return html;
        }

        // CSS para la marca de agua centrada en cada página (detrás del contenido)
        var cssMarcaAgua = $@"
<style>
.marca-agua-preventa {{
    position: fixed;
    top: 50%;
    left: 50%;
    transform: translate(-50%, -50%);
    opacity: 0.3;
    z-index: -1;
    pointer-events: none;
    width: 400px;
    height: auto;
}}
body {{
    position: relative;
    z-index: 1;
}}
@media print {{
    .marca-agua-preventa {{
        position: fixed;
        top: 50%;
        left: 50%;
        transform: translate(-50%, -50%);
        opacity: 0.3;
        z-index: -1;
        -webkit-print-color-adjust: exact;
        print-color-adjust: exact;
    }}
    body {{
        position: relative;
        z-index: 1;
    }}
}}
</style>";

        // Elemento HTML de la imagen de marca de agua
        var imgMarcaAgua = $@"<img src=""{urlMarcaAgua}"" class=""marca-agua-preventa"" alt=""PREVENTA"" />";

        // Insertar el CSS después de <head> o al inicio del HTML
        if (html.Contains("<head>", StringComparison.OrdinalIgnoreCase))
        {
            html = html.Replace("<head>", $"<head>{cssMarcaAgua}", StringComparison.OrdinalIgnoreCase);
        }
        else if (html.Contains("<html>", StringComparison.OrdinalIgnoreCase))
        {
            html = html.Replace("<html>", $"<html><head>{cssMarcaAgua}</head>", StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            // Si no hay estructura HTML estándar, agregar al inicio
            html = cssMarcaAgua + html;
        }

        // Insertar la imagen después de <body> o al final
        if (html.Contains("<body", StringComparison.OrdinalIgnoreCase))
        {
            var indexBodyCierre = html.IndexOf('>', html.IndexOf("<body", StringComparison.OrdinalIgnoreCase));
            if (indexBodyCierre > 0)
            {
                html = html.Insert(indexBodyCierre + 1, imgMarcaAgua);
            }
        }
        else
        {
            // Si no hay <body>, agregar al final
            html += imgMarcaAgua;
        }

        return html;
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
            html = AplicarReemplazoBidireccional(html, "[@directorio]", baseUrl);
        }

        // [@prmFecha] → Fecha actual automática (SIEMPRE se reemplaza)
        var fechaActual = DateTime.Now.ToString("dd/MM/yyyy");
        html = AplicarReemplazoBidireccional(html, "[@prmFecha]", fechaActual);

        // [@prmTipoIdentificacion2] → Versión corta del tipo de identificación
        var tipoId2 = datos.TipoIdentificacion2 ?? datos.TipoIdentificacion ?? string.Empty;
        // Usar método de reemplazo bidireccional para mantener consistencia
        html = AplicarReemplazoBidireccional(html, "[@prmTipoIdentificacion2]", tipoId2);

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

        htmlLimpio = LimpiarSaltosLineaRegex().Replace(htmlLimpio, "\n\n");

        return htmlLimpio.Trim();
    }

    [GeneratedRegex(@"\n{3,}", RegexOptions.Multiline, matchTimeoutMilliseconds: 1000)]
    private static partial Regex LimpiarSaltosLineaRegex();

    [GeneratedRegex(@"<thead[^>]*>.*?</thead>", RegexOptions.Singleline | RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex EliminarTheadRegex();

    [GeneratedRegex(@"width:\s*15px", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Width15PxRegex();

    [GeneratedRegex(@"width:\s*25px", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Width25PxRegex();

    [GeneratedRegex(@"width:\s*24px", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Width24PxRegex();

    [GeneratedRegex(@"width:\s*13px", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Width13PxRegex();

    [GeneratedRegex(@"<tbody[^>]*>(.*?)</tbody>", RegexOptions.Singleline | RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TbodyRegex();

    [GeneratedRegex(@"<tr[^>]*>.*?</tr>", RegexOptions.Singleline | RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TrRegex();

    [GeneratedRegex(@"(<table[^>]*>[\s\S]*?Seguros\s+Atlántida[\s\S]*?Asegurado[\s\S]*?</table>)", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TablaFirmasRegex();

    private static string AplicarReemplazoBidireccional(string html, string codigoVariable, string valorFinal)
    {
        // Reemplazar primero el formato exacto
        html = html.Replace(codigoVariable, valorFinal, StringComparison.OrdinalIgnoreCase);
        
        // Compatibilidad bidireccional entre formatos con y sin corchetes
        if (codigoVariable.StartsWith('[') && codigoVariable.EndsWith(']'))
        {
            // Si viene con corchetes, también buscar sin corchetes: [@prmX] → @prmX
            var codigoSinCorchetes = codigoVariable.TrimStart('[').TrimEnd(']');
            html = html.Replace(codigoSinCorchetes, valorFinal, StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            // Si viene sin corchetes, también buscar con corchetes: @prmX → [@prmX]
            var codigoConCorchetes = $"[{codigoVariable}]";
            html = html.Replace(codigoConCorchetes, valorFinal, StringComparison.OrdinalIgnoreCase);
        }
        
        return html;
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
        EliminarTheadRegex().Replace(html, "");

    private static string ExtraerFilasDelContenido(string html)
    {
        // Intentar extraer del tbody primero
        var tbodyMatch = TbodyRegex().Match(html);
        var contenido = tbodyMatch.Success ? tbodyMatch.Groups[1].Value.Trim() : html;
        return ExtraerFilasSinHeaders(contenido);
    }

    private static string ExtraerFilasSinHeaders(string contenido)
    {
        var filas = TrRegex().Matches(contenido);

        if (filas.Count == 0)
            return contenido;

        var filasSinHeaders = filas.Cast<Match>()
            .Where(fila => !fila.Value.Contains("<th", StringComparison.OrdinalIgnoreCase))
            .Select(fila => fila.Value)
            .ToList();

        var resultado = string.Join(string.Empty, filasSinHeaders);
        return !string.IsNullOrEmpty(resultado) ? resultado : contenido;
    }

    #endregion

    #region Corrección de Tabla de Firmas

    private static string CorregirTablaFirmas(string html)
    {
        if (!ContieneTablaFirmas(html))
            return html;

        var matchTabla = TablaFirmasRegex().Match(html);

        if (!matchTabla.Success)
            return html;

        var tablaCorregida = CorregirAnchosTabla(matchTabla.Value);
        return html.Replace(matchTabla.Value, tablaCorregida);
    }

    private static bool ContieneTablaFirmas(string html) =>
        html.Contains("Seguros Atlántida", StringComparison.OrdinalIgnoreCase) &&
        html.Contains("Asegurado", StringComparison.OrdinalIgnoreCase);

    private static string CorregirAnchosTabla(string tabla) =>
        NormalizarAnchosColumnas(tabla);

    private const string AnchoMinimoColumna = "width: 50px";

    private static string NormalizarAnchosColumnas(string tabla)
    {
        if (string.IsNullOrEmpty(tabla))
            return tabla;

        // Normalizar anchos pequeños a un ancho mínimo estándar o eliminarlos
        // Los anchos muy pequeños (13px, 15px, 24px, 25px) pueden causar problemas de renderizado
        var tablaNormalizada = Width13PxRegex().Replace(tabla, AnchoMinimoColumna);
        tablaNormalizada = Width15PxRegex().Replace(tablaNormalizada, AnchoMinimoColumna);
        tablaNormalizada = Width24PxRegex().Replace(tablaNormalizada, AnchoMinimoColumna);
        tablaNormalizada = Width25PxRegex().Replace(tablaNormalizada, AnchoMinimoColumna);

        return tablaNormalizada;
    }

    #endregion
}
