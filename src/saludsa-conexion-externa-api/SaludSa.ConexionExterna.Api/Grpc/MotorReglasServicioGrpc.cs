using System.Text.Json;
using Grpc.Core;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Puertos;

namespace SaludSa.ConexionExterna.Api.Grpc;

/// <summary>
/// Servicio gRPC del Motor de Reglas. Recibe el body genérico como JSON y delega en el caso de uso.
/// </summary>
public class MotorReglasServicioGrpc : SaludSa.Compartido.Grpc.MotorReglas.MotorReglasGrpc.MotorReglasGrpcBase
{
    private readonly ICalcularIncentivoPorReglaCasoDeUso _calcularIncentivoPorReglaCasoDeUso;
    private readonly ILoggerPort _logger;

    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Inicializa el servicio gRPC del Motor de Reglas.
    /// </summary>
    public MotorReglasServicioGrpc(
        ICalcularIncentivoPorReglaCasoDeUso calcularIncentivoPorReglaCasoDeUso,
        ILoggerPort logger)
    {
        _calcularIncentivoPorReglaCasoDeUso = calcularIncentivoPorReglaCasoDeUso
            ?? throw new ArgumentNullException(nameof(calcularIncentivoPorReglaCasoDeUso));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public override async Task<SaludSa.Compartido.Grpc.MotorReglas.CalcularReglaIncentivoResponse> CalcularReglaIncentivo(
        SaludSa.Compartido.Grpc.MotorReglas.CalcularReglaIncentivoRequest request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.BodyJson))
            {
                return new SaludSa.Compartido.Grpc.MotorReglas.CalcularReglaIncentivoResponse
                {
                    Exito = false,
                    Mensaje = "body_json es requerido.",
                    ResultadoJson = "{}"
                };
            }

            var solicitud = DeserializarBodyARequest(request.BodyJson);
            var respuesta = await _calcularIncentivoPorReglaCasoDeUso
                .EjecutarAsync(solicitud, context.CancellationToken)
                .ConfigureAwait(false);

            var resultadoJson = JsonSerializer.Serialize(new { incentivo = respuesta.Incentivo }, OpcionesJson);
            return new SaludSa.Compartido.Grpc.MotorReglas.CalcularReglaIncentivoResponse
            {
                Exito = true,
                Mensaje = "Incentivo calculado correctamente.",
                ResultadoJson = resultadoJson
            };
        }
        catch (JsonException ex)
        {
            _logger.Error("[MotorReglas] Error al deserializar body_json en gRPC", ex, new Dictionary<string, string>());
            return new SaludSa.Compartido.Grpc.MotorReglas.CalcularReglaIncentivoResponse
            {
                Exito = false,
                Mensaje = "body_json inválido.",
                ResultadoJson = "{}"
            };
        }
        catch (Exception ex)
        {
            _logger.Error("[MotorReglas] Error al calcular regla incentivo en gRPC", ex, new Dictionary<string, string>());
            return new SaludSa.Compartido.Grpc.MotorReglas.CalcularReglaIncentivoResponse
            {
                Exito = false,
                Mensaje = "Error al calcular el incentivo.",
                ResultadoJson = "{}"
            };
        }
    }

    /// <summary>
    /// Deserializa body_json a CalcularIncentivoReglaRequest. Acepta parametrosRegla y validaciones (opcional).
    /// </summary>
    private static CalcularIncentivoReglaRequest DeserializarBodyARequest(string bodyJson)
    {
        using var doc = JsonDocument.Parse(bodyJson);
        var root = doc.RootElement;

        var parametrosRegla = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        if (root.TryGetProperty("parametrosRegla", out var pr))
        {
            foreach (var prop in pr.EnumerateObject())
                parametrosRegla[prop.Name] = ConvertirJsonElementAObjeto(prop.Value);
        }

        var validaciones = new List<ValidacionReglaDto>();
        if (root.TryGetProperty("validaciones", out var val) && val.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in val.EnumerateArray())
            {
                var meta = item.TryGetProperty("meta", out var m) && m.TryGetDecimal(out var md) ? md : 0;
                var ganancia = item.TryGetProperty("ganancia", out var g) && g.TryGetDecimal(out var gd) ? gd : 0;
                var nivel = item.TryGetProperty("nivel", out var n) ? n.GetString() ?? string.Empty : string.Empty;
                validaciones.Add(new ValidacionReglaDto { Meta = meta, Ganancia = ganancia, Nivel = nivel });
            }
        }

        return new CalcularIncentivoReglaRequest
        {
            ParametrosRegla = parametrosRegla,
            Validaciones = validaciones
        };
    }

    private static object? ConvertirJsonElementAObjeto(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.Null or JsonValueKind.Undefined => null,
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number => element.TryGetDecimal(out var d) ? d : (object)element.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Array => element.EnumerateArray()
                .Select(ConvertirJsonElementAObjeto)
                .ToList(),
            JsonValueKind.Object => element.EnumerateObject()
                .ToDictionary(p => p.Name, p => ConvertirJsonElementAObjeto(p.Value), StringComparer.OrdinalIgnoreCase),
            _ => element.GetRawText()
        };
    }
}
