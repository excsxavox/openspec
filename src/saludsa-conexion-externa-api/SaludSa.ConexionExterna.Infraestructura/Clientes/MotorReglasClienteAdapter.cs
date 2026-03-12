using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SaludSa.ConexionExterna.Core.Aplicacion.Config;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Puertos;
using SaludSa.ConexionExterna.Core.Aplicacion.Util;

namespace SaludSa.ConexionExterna.Infraestructura.Clientes;

/// <summary>
/// Adaptador que invoca al Motor de Reglas Nexsa (ExecuteStage) o calcula localmente si BaseUrl está vacía.
/// </summary>
public class MotorReglasClienteAdapter : IMotorReglasCliente
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly MotorReglasClienteOptions _opciones;

    /// <summary>
    /// Inicializa el adaptador con la factoría HTTP y las opciones de configuración.
    /// </summary>
    public MotorReglasClienteAdapter(
        IHttpClientFactory httpClientFactory,
        IOptions<MotorReglasClienteOptions> opciones)
    {
        _httpClientFactory = httpClientFactory
            ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _opciones = opciones?.Value
            ?? throw new ArgumentNullException(nameof(opciones));
    }

    /// <inheritdoc />
    public async Task<CalcularIncentivoReglaRespuesta> CalcularAsync(
        CalcularIncentivoReglaRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_opciones.BaseUrl))
        {
            return CalcularLocalStub(request);
        }

        return await CalcularConMotorExternoAsync(request, cancellationToken).ConfigureAwait(false);
    }

    private async Task<CalcularIncentivoReglaRespuesta> CalcularConMotorExternoAsync(
        CalcularIncentivoReglaRequest request,
        CancellationToken cancellationToken)
    {
        var httpClient = _httpClientFactory.CreateClient("MotorReglas");
        var code = string.IsNullOrWhiteSpace(_opciones.Code) ? "Nexsa" : _opciones.Code;
        var url = $"{_opciones.BaseUrl.TrimEnd('/')}/api/ExecuteStage?code={Uri.EscapeDataString(code)}";

        string bodyJson;
        if (!string.IsNullOrWhiteSpace(request.DataJson))
        {
            bodyJson = request.DataJson;
        }
        else
        {
            var ventas = (double)ParametrosReglaHelper.ObtenerDecimal(request.ParametrosRegla, "ventas");
            var body = new MotorReglasExecuteStageRequestBody
            {
                VentasNexsa = new List<VentaNexsaItem>
                {
                    new VentaNexsaItem
                    {
                        CodigoProductoNexsa = _opciones.CodigoProductoNexsaPorDefecto,
                        PrecioVentaNexsa = ventas,
                        PrimeraCuotaPagadaNexsa = _opciones.PrimeraCuotaPagadaNexsaPorDefecto,
                        VentaDigitalizadaNexsa = _opciones.VentaDigitalizadaNexsaPorDefecto,
                        VentaFinalizadaNexsa = _opciones.VentaFinalizadaNexsaPorDefecto
                    }
                }
            };
            bodyJson = JsonSerializer.Serialize(body, new JsonSerializerOptions { PropertyNamingPolicy = null });
        }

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

        requestMessage.Content = new StringContent(bodyJson, Encoding.UTF8, "application/json");

        var response = await httpClient.SendAsync(requestMessage, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var resultadoJson = ExtraerSoloDatosDeRespuesta(responseJson);
        var incentivo = ExtraerIncentivoDeJson(resultadoJson);

        return new CalcularIncentivoReglaRespuesta
        {
            Incentivo = incentivo,
            ResultadoJson = resultadoJson ?? "{}"
        };
    }

    /// <summary>
    /// Extrae solo el contenido de "Datos" de la respuesta del Motor de Reglas (variable).
    /// Si no existe "Datos", devuelve el JSON completo.
    /// </summary>
    private static string ExtraerSoloDatosDeRespuesta(string? responseJson)
    {
        if (string.IsNullOrWhiteSpace(responseJson)) return "{}";
        try
        {
            using var doc = JsonDocument.Parse(responseJson);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return responseJson;
            if (root.TryGetProperty("Datos", out var datos) && datos.ValueKind == JsonValueKind.Object)
                return datos.GetRawText();
        }
        catch
        {
            // si falla el parseo, devolver original
        }
        return responseJson;
    }

    /// <summary>
    /// Cálculo local cuando BaseUrl está vacía: se devuelve incentivo 0 y resultado vacío.
    /// </summary>
    private static CalcularIncentivoReglaRespuesta CalcularLocalStub(CalcularIncentivoReglaRequest request)
    {
        return new CalcularIncentivoReglaRespuesta { Incentivo = 0, ResultadoJson = "{}" };
    }

    /// <summary>
    /// Extrae el valor numérico del incentivo/comisión del JSON de respuesta del Motor.
    /// Busca en propiedades: Comision, TotalComision, Incentivo, Total, Result.
    /// </summary>
    private static decimal ExtraerIncentivoDeJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return 0;

        using var doc = JsonDocument.Parse(json);
        return ExtraerPrimerDecimal(doc.RootElement);
    }

    private static decimal ExtraerPrimerDecimal(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Number && element.TryGetDecimal(out var d))
            return d;

        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in new[] { "Comision", "TotalComision", "Incentivo", "Total", "Result" })
            {
                if (element.TryGetProperty(prop, out var p) && p.TryGetDecimal(out var v))
                    return v;
            }
            foreach (var prop in element.EnumerateObject())
            {
                var v = ExtraerPrimerDecimal(prop.Value);
                if (v != 0) return v;
            }
        }

        if (element.ValueKind == JsonValueKind.Array && element.GetArrayLength() > 0)
        {
            var v = ExtraerPrimerDecimal(element[0]);
            if (v != 0) return v;
        }

        return 0;
    }

    // Clases internas para serializar el body del Motor de Reglas
    private sealed class MotorReglasExecuteStageRequestBody
    {
        [System.Text.Json.Serialization.JsonPropertyName("VentasNexsa")]
        public List<VentaNexsaItem> VentasNexsa { get; set; } = new();
    }

    private sealed class VentaNexsaItem
    {
        [System.Text.Json.Serialization.JsonPropertyName("CodigoProductoNexsa")]
        public string CodigoProductoNexsa { get; set; } = "FP";

        [System.Text.Json.Serialization.JsonPropertyName("precioVentaNexsa")]
        public double PrecioVentaNexsa { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("PrimeraCuotaPagadaNexsa")]
        public bool PrimeraCuotaPagadaNexsa { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("VentaDigitalizadaNexsa")]
        public bool VentaDigitalizadaNexsa { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("VentaFinalizadaNexsa")]
        public bool VentaFinalizadaNexsa { get; set; }
    }
}
