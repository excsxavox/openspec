using System.Text.Json;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene registros de control de calidad desde CustomerSupport API (endpoint /api/CustomerSupport/qualityControl)
/// </summary>
public class ObtenerControlCalidadCustomerSupportCasoDeUso : IObtenerControlCalidadCustomerSupportCasoDeUso
{
    private const string CLAVE_LOG_CLIENT_ID = "ClientId";
    private const string CLAVE_LOG_MENSAJE = "Mensaje";
    private const string CLAVE_LOG_STATUS_CODE = "StatusCode";
    private const string CLAVE_LOG_STATUS = "Status";

    /// <summary>Ruta del endpoint de control de calidad (se concatena a la BaseUrl de CustomerSupport).</summary>
    private const string RUTA_CONTROL_CALIDAD = "api/CustomerSupport/qualityControl";

    private readonly IClienteHttpExterno _clienteHttpExterno;
    private readonly IOptions<CustomerSupportClienteOptions> _opcionesCustomerSupport;
    private readonly IAffinityClientePort _affinityCliente;
    private readonly ILoggerPort _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Inicializa el caso de uso con las dependencias necesarias
    /// </summary>
    public ObtenerControlCalidadCustomerSupportCasoDeUso(
        IClienteHttpExterno clienteHttpExterno,
        IOptions<CustomerSupportClienteOptions> opcionesCustomerSupport,
        IAffinityClientePort affinityCliente,
        ILoggerPort logger)
    {
        _clienteHttpExterno = clienteHttpExterno ?? throw new ArgumentNullException(nameof(clienteHttpExterno));
        _opcionesCustomerSupport = opcionesCustomerSupport ?? throw new ArgumentNullException(nameof(opcionesCustomerSupport));
        _affinityCliente = affinityCliente ?? throw new ArgumentNullException(nameof(affinityCliente));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la obtención de registros de control de calidad desde CustomerSupport API
    /// </summary>
    /// <param name="clientId">ID del cliente para filtrar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de registros de control de calidad o lista vacía si hay error</returns>
    public async Task<List<ControlCalidadCustomerSupportDto>> EjecutarAsync(
        string clientId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(clientId))
        {
            throw new ArgumentException("El client_id es requerido", nameof(clientId));
        }

        var baseUrl = _opcionesCustomerSupport.Value.BaseUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException(
                "CustomerSupportClienteOptions.BaseUrl no está configurado. " +
                "Debe venir de Key Vault: CustomerSupport--BaseUrl");
        }

        try
        {
            var token = await _affinityCliente.AutenticarAsync(cancellationToken);

            var baseNormalizada = baseUrl.TrimEnd();
            if (!baseNormalizada.EndsWith('/'))
            {
                baseNormalizada += '/';
            }

            var urlCompleta = $"{baseNormalizada}{RUTA_CONTROL_CALIDAD}?client_id={Uri.EscapeDataString(clientId)}";

            var encabezados = new Dictionary<string, string>
            {
                { "Authorization", $"Bearer {token}" }
            };

            var request = new LlamadaExternaRequest
            {
                Url = urlCompleta,
                Metodo = "GET",
                Encabezados = encabezados,
                TimeoutSegundos = 30
            };

            var respuesta = await _clienteHttpExterno.EjecutarAsync(request, cancellationToken);

            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            // DEBUG: ver en consola si llega respuesta del API CustomerSupport
            var preview = ObtenerPreviewContenido(contenidoString);
            Console.WriteLine($"[ControlCalidad] client_id={clientId} | StatusCode={respuesta.CodigoEstado} | ContentLength={contenidoString.Length} | Preview={preview}");

            if (respuesta.CodigoEstado is 404 or 401)
            {
                LogSalida404O401(respuesta.CodigoEstado, clientId);
                return new List<ControlCalidadCustomerSupportDto>();
            }

            if (respuesta.CodigoEstado < 200 || respuesta.CodigoEstado >= 300)
            {
                var mensajeRecortado = contenidoString.Length > 500 ? contenidoString[..500] + "..." : contenidoString;
                _logger.Warning(
                    "Error al consultar control de calidad desde CustomerSupport",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientId },
                        { CLAVE_LOG_STATUS_CODE, respuesta.CodigoEstado.ToString() },
                        { CLAVE_LOG_MENSAJE, mensajeRecortado }
                    });
                return new List<ControlCalidadCustomerSupportDto>();
            }

            var respuestaWrapper = JsonSerializer.Deserialize<ControlCalidadCustomerSupportRespuesta>(
                contenidoString,
                JsonOptions);

            if (respuestaWrapper == null)
            {
                _logger.Warning(
                    "Respuesta nula al consultar control de calidad desde CustomerSupport",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientId }
                    });
                return new List<ControlCalidadCustomerSupportDto>();
            }

            if (!respuestaWrapper.Status)
            {
                var errorMessage = respuestaWrapper.Error?.Message ?? respuestaWrapper.Message ?? "Error desconocido";
                _logger.Warning(
                    "CustomerSupport retornó status false al consultar control de calidad",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientId },
                        { CLAVE_LOG_STATUS, respuestaWrapper.Status.ToString() },
                        { CLAVE_LOG_MENSAJE, errorMessage }
                    });
                return new List<ControlCalidadCustomerSupportDto>();
            }

            var lista = respuestaWrapper.Data ?? new List<ControlCalidadCustomerSupportDto>();
            Console.WriteLine($"[ControlCalidad] client_id={clientId} | Deserializado OK | Data.Count={lista.Count}");
            return lista;
        }
        catch (JsonException ex)
        {
            Console.WriteLine($"[ControlCalidad] JsonException client_id={clientId} | Path={ex.Path} | Line={ex.LineNumber} | Message={ex.Message}");
            _logger.Error(
                "Error al deserializar respuesta de control de calidad desde CustomerSupport. Verificar que la API devuelve { \"status\": bool, \"data\": [ ... ] }.",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, clientId },
                    { "Path", ex.Path ?? "" },
                    { "LineNumber", ex.LineNumber?.ToString() ?? string.Empty }
                });
            return new List<ControlCalidadCustomerSupportDto>();
        }
        catch (Exception ex)
        {
            _logger.Error("Error inesperado al consultar control de calidad desde CustomerSupport", ex);
            return new List<ControlCalidadCustomerSupportDto>();
        }
    }

    /// <summary>
    /// Obtiene una cadena de vista previa del contenido para depuración (vacío, recorte a 300 caracteres o completo).
    /// </summary>
    private static string ObtenerPreviewContenido(string contenidoString)
    {
        if (contenidoString.Length == 0)
        {
            return "(vacío)";
        }

        if (contenidoString.Length > 300)
        {
            return contenidoString[..300] + "...";
        }

        return contenidoString;
    }

    /// <summary>
    /// Registra en log la salida por código 404 o 401 y no realiza otra acción.
    /// </summary>
    private void LogSalida404O401(int codigoEstado, string clientId)
    {
        if (codigoEstado == 404)
        {
            _logger.Info(
                "No se encontraron registros de control de calidad para el cliente",
                new Dictionary<string, string> { { CLAVE_LOG_CLIENT_ID, clientId } });
            return;
        }

        _logger.Warning(
            "CustomerSupport rechazó la solicitud de control de calidad (401 No autorizado). Verificar token y configuración.",
            new Dictionary<string, string>
            {
                { CLAVE_LOG_CLIENT_ID, clientId },
                { CLAVE_LOG_STATUS_CODE, "401" }
            });
    }
}
