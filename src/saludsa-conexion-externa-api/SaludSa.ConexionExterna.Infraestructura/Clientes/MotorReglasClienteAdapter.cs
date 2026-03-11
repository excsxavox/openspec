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

        using var requestMessage = new HttpRequestMessage(HttpMethod.Post, url);

        requestMessage.Headers.Add(
            "x-plan",
            $"{{\"plan\":{{\"codigo\":\"{_opciones.PlanCodigo}\",\"version\":{_opciones.PlanVersion}}}}}");
        requestMessage.Headers.Add("x-stageCode", _opciones.StageCode);

        if (!string.IsNullOrWhiteSpace(_opciones.BearerToken))
        {
            requestMessage.Headers.Authorization = new AuthenticationHeaderValue(
                "Bearer", _opciones.BearerToken);
        }

        var bodyJson = JsonSerializer.Serialize(body, new JsonSerializerOptions { PropertyNamingPolicy = null });
        requestMessage.Content = new StringContent(bodyJson, Encoding.UTF8, "application/json");

        var response = await httpClient.SendAsync(requestMessage, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var incentivo = ExtraerIncentivoDeJson(responseJson);

        return new CalcularIncentivoReglaRespuesta { Incentivo = incentivo };
    }

    /// <summary>
    /// Cálculo local POC: mayor nivel donde ventas >= meta, incentivo = ventas * ganancia de ese nivel.
    /// </summary>
    private static CalcularIncentivoReglaRespuesta CalcularLocalStub(CalcularIncentivoReglaRequest request)
    {
        if (request.Validaciones == null || request.Validaciones.Count == 0)
            return new CalcularIncentivoReglaRespuesta { Incentivo = 0 };

        var ventas = ParametrosReglaHelper.ObtenerDecimal(request.ParametrosRegla, "ventas");
        var ordenadas = request.Validaciones.OrderBy(v => v.Meta).ToList();
        ValidacionReglaDto? nivelAplicable = null;

        foreach (var v in ordenadas)
        {
            if (ventas >= v.Meta)
                nivelAplicable = v;
        }

        if (nivelAplicable == null)
            return new CalcularIncentivoReglaRespuesta { Incentivo = 0 };

        return new CalcularIncentivoReglaRespuesta { Incentivo = ventas * nivelAplicable.Ganancia };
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
