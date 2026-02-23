using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso orquestador para generar certificados con datos reales.
/// Coordina la obtención de plantillas, normalización HTML, reemplazo de variables,
/// marca de agua y procesamiento de imágenes.
/// </summary>
public class GenerarCertificadoCasoDeUso : IGenerarCertificadoCasoDeUso
{
    private readonly IServicioAffinityApi _servicioAffinityApi;
    private readonly ICatalogoCertificadosServicio _catalogoCertificadosServicio;
    private readonly IServicioImagenes _servicioImagenes;
    private readonly IServicioProcesamientoHtml _servicioProcesamientoHtml;
    private readonly IServicioMarcaAgua _servicioMarcaAgua;
    private readonly IServicioReemplazoVariables _servicioReemplazoVariables;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly ILogger<GenerarCertificadoCasoDeUso>? _logger;

    /// <summary>
    /// Inicializa una nueva instancia del caso de uso de generación de certificados
    /// </summary>
    /// <param name="servicioAffinityApi">Servicio para obtener plantillas desde Affinity</param>
    /// <param name="catalogoCertificadosServicio">Servicio para obtener el catálogo de variables</param>
    /// <param name="servicioImagenes">Servicio para procesar imágenes y obtener URLs</param>
    /// <param name="servicioProcesamientoHtml">Servicio de normalización y limpieza de HTML</param>
    /// <param name="servicioMarcaAgua">Servicio de marca de agua y número de certificado</param>
    /// <param name="servicioReemplazoVariables">Servicio de reemplazo de variables en plantillas</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    /// <param name="logger">Logger opcional para consola (plantilla Affinity)</param>
    public GenerarCertificadoCasoDeUso(
        IServicioAffinityApi servicioAffinityApi,
        ICatalogoCertificadosServicio catalogoCertificadosServicio,
        IServicioImagenes servicioImagenes,
        IServicioProcesamientoHtml servicioProcesamientoHtml,
        IServicioMarcaAgua servicioMarcaAgua,
        IServicioReemplazoVariables servicioReemplazoVariables,
        ILoggerPort loggerEventGrid,
        ILogger<GenerarCertificadoCasoDeUso>? logger = null)
    {
        _servicioAffinityApi = servicioAffinityApi ?? throw new ArgumentNullException(nameof(servicioAffinityApi));
        _catalogoCertificadosServicio = catalogoCertificadosServicio ?? throw new ArgumentNullException(nameof(catalogoCertificadosServicio));
        _servicioImagenes = servicioImagenes ?? throw new ArgumentNullException(nameof(servicioImagenes));
        _servicioProcesamientoHtml = servicioProcesamientoHtml ?? throw new ArgumentNullException(nameof(servicioProcesamientoHtml));
        _servicioMarcaAgua = servicioMarcaAgua ?? throw new ArgumentNullException(nameof(servicioMarcaAgua));
        _servicioReemplazoVariables = servicioReemplazoVariables ?? throw new ArgumentNullException(nameof(servicioReemplazoVariables));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _logger = logger;
    }

    /// <summary>
    /// Ejecuta la generación completa de un certificado
    /// </summary>
    /// <param name="request">Datos del certificado a generar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado con las plantillas HTML procesadas</returns>
    public async Task<Resultado<GenerarCertificadoResponse>> EjecutarAsync(
        GenerarCertificadoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var plantillas = await ObtenerPlantillasAsync(request, cancellationToken);
            if (plantillas == null || plantillas.Count == 0)
            {
                return Resultado<GenerarCertificadoResponse>.Fallo(
                    "No se encontraron plantillas de certificado configuradas para esta venta. Por favor, contacte al administrador del sistema.");
            }

            _logger?.LogInformation(
                "[Certificado.PlantillaAffinity] Para descargar esta misma plantilla con el script: client_type_id={ClientTypeId}, plan_id={PlanId}, payment_type_id={PaymentTypeId}",
                request.idTipoCliente,
                request.idPlan,
                request.idTipoPago);

            LogPlantillasDesdeAffinity(plantillas);

            var catalogo = await ObtenerCatalogoVariablesAsync(cancellationToken);
            if (catalogo == null)
            {
                return Resultado<GenerarCertificadoResponse>.Fallo(
                    "No se pudo obtener el catálogo de variables CERTIFICADOS");
            }

            var plantillasProcesadas = new List<string>(plantillas.Count);
            foreach (var plantilla in plantillas)
            {
                var htmlProcesado = await ProcesarPlantillaAsync(plantilla, catalogo, request, cancellationToken);
                plantillasProcesadas.Add(htmlProcesado);
            }

            var variablesEncontradas = catalogo.Variables
                .Select(v => v.CodigoVariable)
                .ToList();

            var response = new GenerarCertificadoResponse(
                PlantillasHtml: plantillasProcesadas,
                TotalPlantillas: plantillasProcesadas.Count,
                VariablesReemplazadas: variablesEncontradas.Count,
                VariablesEncontradas: variablesEncontradas);

            return Resultado<GenerarCertificadoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al generar certificado", ex);
            return Resultado<GenerarCertificadoResponse>.Fallo($"Error al generar certificado: {ex.Message}");
        }
    }

    /// <summary>
    /// Pipeline de procesamiento para cada página HTML del certificado:
    /// 1. Normalizar HTML (caracteres escapados + variables a formato canónico)
    /// 2. Reemplazar variables del catálogo
    /// 3. Reemplazar número de certificado
    /// 4. Corregir tabla de firmas
    /// 5. Limpiar variables no reemplazadas
    /// 6. Aplicar marca de agua si corresponde
    /// 7. Procesar imágenes (convertir a Base64)
    /// </summary>
    private async Task<string> ProcesarPlantillaAsync(
        string htmlCrudo,
        CatalogoCompleto catalogo,
        GenerarCertificadoRequest request,
        CancellationToken cancellationToken)
    {
        var html = _servicioProcesamientoHtml.NormalizarHtml(htmlCrudo);

        html = _servicioReemplazoVariables.ReemplazarVariables(html, catalogo, request);

        html = _servicioMarcaAgua.ReemplazarNumeroCertificado(html, request.NumeroCertificado);

        html = _servicioProcesamientoHtml.CorregirTablaFirmas(html);

        html = _servicioProcesamientoHtml.LimpiarVariablesNoReemplazadas(html);

        html = _servicioMarcaAgua.AplicarMarcaAguaSiCorresponde(
            html, request.EsReimpresion, _servicioImagenes.ObtenerUrlMarcaAgua());

        html = await _servicioImagenes.ProcesarImagenesEnHtmlAsync(html, cancellationToken);

        return html;
    }

    /// <summary>
    /// Registra cómo llega la plantilla desde Affinity: variables @prm encontradas y fragmento del HTML (cabecera).
    /// </summary>
    private void LogPlantillasDesdeAffinity(List<string> plantillas)
    {
        const int longitudSnippet = 1200;
        var regexVariables = new Regex(@"@prm[A-Za-z0-9_]+", RegexOptions.None);

        for (var i = 0; i < plantillas.Count; i++)
        {
            var html = plantillas[i] ?? string.Empty;
            var variables = regexVariables.Matches(html)
                .Select(m => m.Value)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(v => v, StringComparer.OrdinalIgnoreCase)
                .ToList();
            var variablesTexto = string.Join(", ", variables);
            var snippet = html.Length <= longitudSnippet ? html : html.Substring(0, longitudSnippet) + "...";
            var mensaje = $"[Certificado.PlantillaAffinity] Plantilla {i + 1}/{plantillas.Count}: Longitud={html.Length}, Variables: {variablesTexto}";

            _logger?.LogInformation("{Mensaje}", mensaje);

            _loggerEventGrid.Info(
                mensaje,
                new Dictionary<string, string>
                {
                    { "IndicePlantilla", (i + 1).ToString() },
                    { "TotalPlantillas", plantillas.Count.ToString() },
                    { "LongitudHtml", html.Length.ToString() },
                    { "VariablesPrmEncontradas", variablesTexto },
                    { "SnippetHtml", snippet }
                });
        }
    }

    /// <summary>
    /// Obtiene las plantillas HTML desde la API de Affinity
    /// </summary>
    private async Task<List<string>?> ObtenerPlantillasAsync(
        GenerarCertificadoRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var plantillas = await _servicioAffinityApi.ObtenerPlantillasCertificadoAsync(
                request.idTipoCliente,
                request.idPlan,
                request.idTipoPago,
                cancellationToken);

            return plantillas is { Count: > 0 } ? plantillas : null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener plantillas de certificado desde Affinity", ex);
            throw;
        }
    }

    /// <summary>
    /// Obtiene el catálogo de variables de certificados
    /// </summary>
    private async Task<CatalogoCompleto?> ObtenerCatalogoVariablesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var catalogo = await _catalogoCertificadosServicio.ObtenerCatalogoAsync(cancellationToken);
            return catalogo is { Variables.Count: > 0 } ? catalogo : null;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
