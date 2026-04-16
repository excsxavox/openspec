using System.Text.Json;
using Grpc.Core;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.MotorReglas;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Infraestructura.Incentivos;

/// <summary>
/// Cliente gRPC para consumir el Motor de Reglas (Conexión Externa) y calcular incentivo por regla.
/// Envía el body como JSON (parametrosRegla, parametros); el gRPC lo reenvía tal cual al API del Motor de Reglas.
/// </summary>
public class CalcularIncentivoReglaCliente : ICalcularIncentivoReglaCliente
{
    private readonly MotorReglasGrpc.MotorReglasGrpcClient _motorReglasClient;
    private readonly ILoggerPort _loggerPort;
    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Constructor del cliente gRPC del Motor de Reglas de incentivos.
    /// </summary>
    public CalcularIncentivoReglaCliente(
        MotorReglasGrpc.MotorReglasGrpcClient motorReglasClient,
        IOptions<CalcularIncentivoReglaClienteOpciones> opciones,
        ILoggerPort loggerPort)
    {
        _motorReglasClient = motorReglasClient ?? throw new ArgumentNullException(nameof(motorReglasClient));
        _loggerPort = loggerPort ?? throw new ArgumentNullException(nameof(loggerPort));
        _ = opciones ?? throw new ArgumentNullException(nameof(opciones));
    }

    /// <inheritdoc />
    public async Task<CalcularReglaResponse> CalcularAsync(
        CalcularReglaRequest solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);

        try
        {
            var parametrosPayload = ConstruirCuerpoParametrosMotor(solicitud);
            var payload = new
            {
                parametrosRegla = solicitud.ParametrosRegla,
                parametros = parametrosPayload
            };

            var bodyJson = JsonSerializer.Serialize(payload, OpcionesJson);
            var request = new CalcularReglaIncentivoRequest
            {
                BodyJson = bodyJson,
                XStageCode = solicitud.XStageCode ?? string.Empty,
                XPlan = string.Empty
            };

            var response = await _motorReglasClient
                .CalcularReglaIncentivoAsync(request, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            if (!response.Exito)
            {
                var mensajeErrorMotor = response.Mensaje ?? "Error sin mensaje del motor de reglas.";
                _loggerPort.Error(
                    "Motor de Reglas devolvió error: " + mensajeErrorMotor,
                    new InvalidOperationException(mensajeErrorMotor));
                throw new ErrorOperacionException(mensajeErrorMotor);
            }

            var resultado = string.IsNullOrWhiteSpace(response.ResultadoJson)
                ? new Dictionary<string, object?>()
                : ParsearResultadoJson(response.ResultadoJson);

            return new CalcularReglaResponse { Resultado = resultado };
        }
        catch (RpcException ex)
        {
            _loggerPort.Error("Error gRPC al llamar al Motor de Reglas de incentivos", ex);
            throw new ErrorOperacionException("Error al llamar al motor de reglas de incentivos", ex);
        }
        catch (Exception ex)
        {
            _loggerPort.Error("Error inesperado al llamar al motor de reglas de incentivos", ex);
            throw new ErrorOperacionException("Error inesperado al calcular incentivo por regla", ex);
        }
    }

    private static object ConstruirCuerpoParametrosMotor(CalcularReglaRequest solicitud)
    {
        if (solicitud.ParametrosMotorObjeto is { Count: > 0 })
            return solicitud.ParametrosMotorObjeto;

        if (solicitud.ParametrosListaMotor is { Count: > 0 })
            return solicitud.ParametrosListaMotor.ToList();

        return ConstruirParametrosComoObjeto(solicitud.Parametros);
    }

    /// <summary>
    /// Construye un diccionario donde la clave es el nombre del parámetro y el valor es el valor parseado según TipoParametro.
    /// </summary>
    private static Dictionary<string, object?> ConstruirParametrosComoObjeto(IReadOnlyList<ParametroItemDto> parametros)
    {
        var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in parametros)
        {
            var clave = p.Parametro ?? string.Empty;
            if (string.IsNullOrEmpty(clave))
                continue;
            dict[clave] = ParsearValorPorTipo(p.Valor, p.TipoParametro);
        }
        return dict;
    }

    private static object? ParsearValorPorTipo(string? valor, string? tipoParametro)
    {
        if (valor == null)
            return null;
        var tipo = (tipoParametro ?? "string").Trim();
        if (string.IsNullOrEmpty(tipo))
            return valor;
        return ParsearSegunTipo(valor, tipo);
    }

    private static object? ParsearSegunTipo(string valor, string tipo)
    {
        return tipo.ToUpperInvariant() switch
        {
            "INT" or "INT32" => int.TryParse(valor, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var i) ? i : valor,
            "LONG" or "INT64" => long.TryParse(valor, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var l) ? l : valor,
            "DECIMAL" => decimal.TryParse(valor, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : valor,
            "DOUBLE" => double.TryParse(valor, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var db) ? db : valor,
            "BOOL" or "BOOLEAN" => bool.TryParse(valor, out var b) ? b : valor,
            _ => valor
        };
    }

    private Dictionary<string, object?> ParsearResultadoJson(string resultadoJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(resultadoJson);
            var dict = new Dictionary<string, object?>();
            foreach (var prop in doc.RootElement.EnumerateObject())
                dict[prop.Name] = ConvertirJsonElementAObjeto(prop.Value);
            return dict;
        }
        catch (Exception ex)
        {
            _loggerPort.Error("[Incentivos] Error al parsear ResultadoJson del Motor de Reglas; se devuelve diccionario vacío.", ex);
            return new Dictionary<string, object?>();
        }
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
                .ToDictionary(p => p.Name, p => ConvertirJsonElementAObjeto(p.Value)),
            _ => element.GetRawText()
        };
    }
}
