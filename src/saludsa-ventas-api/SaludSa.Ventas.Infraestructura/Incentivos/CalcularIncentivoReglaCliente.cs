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
/// Envía el body como JSON genérico (parametrosRegla, parametros) y recibe resultado_json.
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
            var payload = new
            {
                parametrosRegla = solicitud.ParametrosRegla,
                parametros = solicitud.Parametros.Select(p => new
                {
                    valor = p.Valor,
                    parametro = p.Parametro,
                    tipoParametro = p.TipoParametro,
                    calculoExtra = p.CalculoExtra
                }).ToList()
            };

            var bodyJson = JsonSerializer.Serialize(payload, OpcionesJson);
            var request = new CalcularReglaIncentivoRequest { BodyJson = bodyJson };

            var response = await _motorReglasClient
                .CalcularReglaIncentivoAsync(request, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            if (!response.Exito)
            {
                _loggerPort.Error(
                    "Motor de Reglas devolvió error: " + response.Mensaje,
                    new InvalidOperationException(response.Mensaje));
                throw new ErrorOperacionException(response.Mensaje);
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
        catch (ErrorOperacionException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _loggerPort.Error("Error inesperado al llamar al motor de reglas de incentivos", ex);
            throw new ErrorOperacionException("Error inesperado al calcular incentivo por regla", ex);
        }
    }

    private static IReadOnlyDictionary<string, object?> ParsearResultadoJson(string resultadoJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(resultadoJson);
            var dict = new Dictionary<string, object?>();
            foreach (var prop in doc.RootElement.EnumerateObject())
                dict[prop.Name] = ConvertirJsonElementAObjeto(prop.Value);
            return dict;
        }
        catch
        {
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
