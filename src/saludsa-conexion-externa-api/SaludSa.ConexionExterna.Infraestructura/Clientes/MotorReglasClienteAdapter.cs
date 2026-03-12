using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SaludSa.ConexionExterna.Core.Aplicacion.Config;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Puertos;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.ConexionExterna.Infraestructura.Clientes;

/// <summary>
/// Adaptador que invoca al Motor de Reglas Nexsa (ExecuteStage) o calcula localmente si BaseUrl está vacía.
/// </summary>
public class MotorReglasClienteAdapter : IMotorReglasCliente
{
    private const string JSON_OBJETO_VACIO = "{}";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly MotorReglasClienteOptions _opciones;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el adaptador con la factoría HTTP, las opciones de configuración y el logger.
    /// </summary>
    public MotorReglasClienteAdapter(
        IHttpClientFactory httpClientFactory,
        IOptions<MotorReglasClienteOptions> opciones,
        ILoggerPort logger)
    {
        _httpClientFactory = httpClientFactory
            ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _opciones = opciones?.Value
            ?? throw new ArgumentNullException(nameof(opciones));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<CalcularIncentivoReglaRespuesta> CalcularAsync(
        CalcularIncentivoReglaRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_opciones.BaseUrl))
        {
            return CalcularLocalStub();
        }

        return await CalcularConMotorExternoAsync(request, cancellationToken).ConfigureAwait(false);
    }

    private async Task<CalcularIncentivoReglaRespuesta> CalcularConMotorExternoAsync(
        CalcularIncentivoReglaRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.DataJson))
        {
            throw new InvalidOperationException(
                "DataJson es requerido para llamar al Motor de Reglas. El contexto (body JSON) debe enviarse desde el llamador.");
        }

        var httpClient = _httpClientFactory.CreateClient("MotorReglas");
        var code = string.IsNullOrWhiteSpace(_opciones.Code) ? "Nexsa" : _opciones.Code;
        var url = $"{_opciones.BaseUrl.TrimEnd('/')}/api/ExecuteStage?code={Uri.EscapeDataString(code)}";

        using var requestMessage = new HttpRequestMessage(HttpMethod.Post, url);

        var xPlan = !string.IsNullOrWhiteSpace(request.XPlan)
            ? request.XPlan
            : $"{{\"plan\":{{\"codigo\":\"{_opciones.PlanCodigo}\",\"version\":{_opciones.PlanVersion}}}}}";
        var xStageCode = !string.IsNullOrWhiteSpace(request.XStageCode)
            ? request.XStageCode
            : _opciones.StageCode;

        requestMessage.Headers.Add("x-plan", xPlan);
        requestMessage.Headers.Add("x-stageCode", xStageCode ?? string.Empty);

        if (!string.IsNullOrWhiteSpace(_opciones.BearerToken))
        {
            requestMessage.Headers.Authorization = new AuthenticationHeaderValue(
                "Bearer", _opciones.BearerToken);
        }

        requestMessage.Content = new StringContent(request.DataJson, Encoding.UTF8, "application/json");

        var response = await httpClient.SendAsync(requestMessage, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var resultadoJson = ExtraerSoloDatosDeRespuesta(responseJson);

        return new CalcularIncentivoReglaRespuesta
        {
            ResultadoJson = resultadoJson ?? JSON_OBJETO_VACIO
        };
    }

    /// <summary>
    /// Extrae solo el contenido de "Datos" de la respuesta del Motor de Reglas (variable).
    /// Si no existe "Datos", devuelve el JSON completo.
    /// </summary>
    private string ExtraerSoloDatosDeRespuesta(string? responseJson)
    {
        if (string.IsNullOrWhiteSpace(responseJson)) return JSON_OBJETO_VACIO;
        try
        {
            using var doc = JsonDocument.Parse(responseJson);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return responseJson;
            if (root.TryGetProperty("Datos", out var datos) && datos.ValueKind == JsonValueKind.Object)
                return datos.GetRawText();
        }
        catch (Exception ex)
        {
            _logger.Error("[MotorReglas] Error al parsear respuesta JSON al extraer Datos; se devuelve respuesta original.", ex);
        }
        return responseJson;
    }

    /// <summary>
    /// Respuesta vacía cuando BaseUrl no está configurada (ej. entorno local sin Motor de Reglas).
    /// </summary>
    private static CalcularIncentivoReglaRespuesta CalcularLocalStub()
    {
        return new CalcularIncentivoReglaRespuesta { ResultadoJson = JSON_OBJETO_VACIO };
    }
}
