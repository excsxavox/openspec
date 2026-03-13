using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using HotChocolate;
using HotChocolate.Execution;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.IncentivoFunction.Function;

/// <summary>
/// Adaptador de entrada HTTP que expone el endpoint GraphQL POST /api/graphql.
/// Recibe la solicitud GraphQL, la ejecuta con HotChocolate y devuelve la respuesta JSON estándar.
/// </summary>
public class FnGraphQL
{
    private readonly IRequestExecutorResolver _executorResolver;
    private readonly ILoggerPort _logger;

    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Inicializa el adaptador GraphQL.
    /// </summary>
    public FnGraphQL(IRequestExecutorResolver executorResolver, ILoggerPort logger)
    {
        _executorResolver = executorResolver ?? throw new ArgumentNullException(nameof(executorResolver));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// POST /api/graphql
    /// Acepta el formato estándar GraphQL over HTTP:
    /// { "query": "...", "variables": { ... }, "operationName": "..." }
    /// </summary>
    [Function("GraphQL")]
    public async Task<HttpResponseData> Post(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "graphql")] HttpRequestData request,
        FunctionContext context)
    {
        try
        {
            var body = await request.ReadAsStringAsync() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(body))
                return await BadRequest(request, "El cuerpo de la solicitud está vacío.");

            GraphQlHttpRequest? gqlRequest;
            try
            {
                gqlRequest = JsonSerializer.Deserialize<GraphQlHttpRequest>(body, _jsonOptions);
            }
            catch (JsonException)
            {
                return await BadRequest(request, "El cuerpo no es un JSON válido.");
            }

            if (gqlRequest is null || string.IsNullOrWhiteSpace(gqlRequest.Query))
                return await BadRequest(request, "El campo 'query' es requerido.");

            // Obtener el executor de HotChocolate (singleton reutilizable)
            var executor = await _executorResolver.GetRequestExecutorAsync(
                cancellationToken: context.CancellationToken);

            // Construir la solicitud GraphQL
            var requestBuilder = QueryRequestBuilder.New()
                .SetQuery(gqlRequest.Query)
                .SetServices(context.InstanceServices);  // Usa el contenedor scoped del request

            if (!string.IsNullOrEmpty(gqlRequest.OperationName))
                requestBuilder.SetOperation(gqlRequest.OperationName);

            if (gqlRequest.Variables is { } vars)
            {
                var varDict = JsonSerializer.Deserialize<Dictionary<string, object?>>(
                    vars.GetRawText(), _jsonOptions);
                if (varDict is not null)
                {
                    var varsDesnormalizados = varDict.ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value is JsonElement je ? DesempacarJsonElement(je) : kvp.Value);
                    requestBuilder.SetVariableValues(varsDesnormalizados);
                }
            }

            // Ejecutar y serializar respuesta
            await using var result = await executor.ExecuteAsync(
                requestBuilder.Create(), context.CancellationToken);

            var response = request.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/json; charset=utf-8");

            // IQueryResult extends IExecutionResult; ToJson() es extensión de HotChocolate.Execution
            var json = result is IQueryResult qr
                ? qr.ToJson()
                : "{\"errors\":[{\"message\":\"Tipo de resultado no soportado.\"}]}";

            await response.WriteStringAsync(json);
            return response;
        }
        catch (Exception ex)
        {
            _logger.Error("Error procesando solicitud GraphQL", ex);
            var error = request.CreateResponse(HttpStatusCode.InternalServerError);
            await error.WriteStringAsync("Error interno al procesar la solicitud GraphQL.");
            return error;
        }
    }

    private static async Task<HttpResponseData> BadRequest(HttpRequestData request, string mensaje)
    {
        var response = request.CreateResponse(HttpStatusCode.BadRequest);
        await response.WriteStringAsync(mensaje);
        return response;
    }

    private static object? DesempacarJsonElement(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String  => element.GetString(),
        JsonValueKind.Number  => element.TryGetInt64(out var l) ? l : element.GetDouble(),
        JsonValueKind.True    => true,
        JsonValueKind.False   => false,
        JsonValueKind.Null    => null,
        JsonValueKind.Array   => element.EnumerateArray()
                                        .Select(DesempacarJsonElement)
                                        .ToList(),
        JsonValueKind.Object  => element.EnumerateObject()
                                        .ToDictionary(p => p.Name, p => DesempacarJsonElement(p.Value)),
        _                     => element.GetRawText()
    };
}

/// <summary>
/// DTO para deserializar la solicitud GraphQL over HTTP estándar.
/// </summary>
internal sealed record GraphQlHttpRequest(
    [property: JsonPropertyName("query")]         string        Query,
    [property: JsonPropertyName("operationName")] string?       OperationName = null,
    [property: JsonPropertyName("variables")]      JsonElement?  Variables     = null);
