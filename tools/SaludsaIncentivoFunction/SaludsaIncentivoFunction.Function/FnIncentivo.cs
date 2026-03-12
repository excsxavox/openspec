using System.Net;
using System.Text.Json;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.IncentivoFunction.Application.Puertos;

namespace SaludSa.IncentivoFunction.Function;

/// <summary>
/// Adaptador de entrada (Azure Function HTTP) que expone operaciones sobre incentivos.
/// Delega toda la lógica al caso de uso; no contiene lógica de negocio.
/// </summary>
public class FnIncentivo
{
    private readonly ILoggerPort _logger;
    private readonly IConsultarIncentivosUseCase _consultarUseCase;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Inicializa el adaptador HTTP de incentivos.
    /// </summary>
    public FnIncentivo(ILoggerPort logger, IConsultarIncentivosUseCase consultarUseCase)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _consultarUseCase = consultarUseCase ?? throw new ArgumentNullException(nameof(consultarUseCase));
    }

    /// <summary>
    /// GET /api/incentivos?idCompania={idCompania}
    /// Devuelve todos los incentivos activos de una compañía.
    /// </summary>
    [Function("ObtenerIncentivos")]
    public async Task<HttpResponseData> ObtenerIncentivos(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "incentivos")] HttpRequestData request,
        FunctionContext context)
    {
        try
        {
            var idCompaniaStr = ObtenerParametroQuery(request.Url.Query, "idCompania");

            if (!int.TryParse(idCompaniaStr, out var idCompania) || idCompania <= 0)
            {
                var badRequest = request.CreateResponse(HttpStatusCode.BadRequest);
                await badRequest.WriteStringAsync("El parámetro 'idCompania' es requerido y debe ser un número válido.");
                return badRequest;
            }

            var incentivos = await _consultarUseCase.EjecutarAsync(idCompania, context.CancellationToken);

            var response = request.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/json; charset=utf-8");
            await response.WriteStringAsync(JsonSerializer.Serialize(incentivos, _jsonOptions));
            return response;
        }
        catch (Exception ex)
        {
            _logger.Error("Error al obtener incentivos", ex);
            var error = request.CreateResponse(HttpStatusCode.InternalServerError);
            await error.WriteStringAsync("Error interno al procesar la solicitud.");
            return error;
        }
    }

    /// <summary>
    /// GET /api/incentivos/{id}
    /// Devuelve un incentivo por su Id.
    /// </summary>
    [Function("ObtenerIncentivoPorId")]
    public async Task<HttpResponseData> ObtenerIncentivoPorId(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "incentivos/{id}")] HttpRequestData request,
        string id,
        FunctionContext context)
    {
        try
        {
            if (!int.TryParse(id, out var idInt) || idInt <= 0)
            {
                var badRequest = request.CreateResponse(HttpStatusCode.BadRequest);
                await badRequest.WriteStringAsync("El parámetro 'id' debe ser un número entero válido.");
                return badRequest;
            }

            var incentivo = await _consultarUseCase.ObtenerPorIdAsync(idInt, context.CancellationToken);

            if (incentivo is null)
            {
                var notFound = request.CreateResponse(HttpStatusCode.NotFound);
                await notFound.WriteStringAsync($"No se encontró el incentivo con Id={idInt}.");
                return notFound;
            }

            var response = request.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/json; charset=utf-8");
            await response.WriteStringAsync(JsonSerializer.Serialize(incentivo, _jsonOptions));
            return response;
        }
        catch (Exception ex)
        {
            _logger.Error("Error al obtener incentivo Id=" + id, ex);
            var error = request.CreateResponse(HttpStatusCode.InternalServerError);
            await error.WriteStringAsync("Error interno al procesar la solicitud.");
            return error;
        }
    }

    /// <summary>
    /// Extrae el valor de un parámetro del query string de la URL sin dependencias externas.
    /// </summary>
    private static string? ObtenerParametroQuery(string queryString, string parametro)
    {
        var query = queryString.TrimStart('?');
        foreach (var par in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var partes = par.Split('=', 2);
            if (partes.Length == 2 &&
                string.Equals(Uri.UnescapeDataString(partes[0]), parametro, StringComparison.OrdinalIgnoreCase))
            {
                return Uri.UnescapeDataString(partes[1]);
            }
        }
        return null;
    }
}
