using System.Text.Json;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene gestiones de atención al cliente desde CustomerSupport API (endpoint /api/CustomerSupport/customerService)
/// </summary>
public class ObtenerCustomerServiceCustomerSupportCasoDeUso : IObtenerCustomerServiceCustomerSupportCasoDeUso
{
    private const string CLAVE_LOG_CLIENT_ID = "ClientId";
    private const string CLAVE_LOG_MENSAJE = "Mensaje";
    private const string CLAVE_LOG_STATUS_CODE = "StatusCode";
    private const string CLAVE_LOG_STATUS = "Status";

    /// <summary>Ruta del endpoint de atención al cliente (se concatena a la BaseUrl de CustomerSupport).</summary>
    private const string RUTA_CUSTOMER_SERVICE = "api/CustomerSupport/customerService";
/// Caso de uso que obtiene customer service desde CustomerSupport API (GET api/CustomerSupport/customerService?client_id=...).
/// La llamada se hace desde Conexión Externa al servicio externo con BaseUrl de CustomerSupport.
/// </summary>
public class ObtenerCustomerServiceCustomerSupportCasoDeUso : IObtenerCustomerServiceCustomerSupportCasoDeUso
{
    private const string ClaveLogClientId = "ClientId";
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogStatusCode = "StatusCode";

    /// <summary>Ruta del endpoint (se concatena a la BaseUrl de CustomerSupport).</summary>
    private const string RutaCustomerService = "api/CustomerSupport/customerService";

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
    public ObtenerCustomerServiceCustomerSupportCasoDeUso(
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
    /// Ejecuta la obtención de gestiones de atención al cliente desde CustomerSupport API
    /// </summary>
    /// <param name="clientId">ID del cliente para filtrar las gestiones</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de gestiones de atención al cliente o lista vacía si hay error</returns>
    public async Task<List<CustomerServiceCustomerSupportDto>> EjecutarAsync(
    /// Ejecuta la obtención de customer service desde CustomerSupport API
    /// </summary>
    /// <param name="clientId">ID del cliente (client_id en la URL externa)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado con Exito, Mensaje y Contenido (cuerpo de la respuesta)</returns>
    public async Task<ObtenerCustomerServiceCustomerSupportResultado> EjecutarAsync(
        string clientId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(clientId))
        {
            _logger.Warning(
                "Se intentó consultar customerService con client_id vacío",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, "null o vacío" }
                });
            return new List<CustomerServiceCustomerSupportDto>();
                new Dictionary<string, string> { { ClaveLogClientId, "null o vacío" } });
            return new ObtenerCustomerServiceCustomerSupportResultado(false, "client_id es requerido", string.Empty);
        }

        var baseUrl = _opcionesCustomerSupport.Value.BaseUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException(
                "CustomerSupportClienteOptions.BaseUrl no está configurado. " +
                "Debe venir de Key Vault: CustomerSupport--BaseUrl");
                "CustomerSupportClienteOptions.BaseUrl no está configurado. Debe venir de Key Vault: CustomerSupport--BaseUrl");
        }

        try
        {
            var token = await _affinityCliente.AutenticarAsync(cancellationToken);

            var baseNormalizada = baseUrl.TrimEnd();
            if (!baseNormalizada.EndsWith('/'))
            {
                baseNormalizada += '/';
            }

            var urlCompleta = $"{baseNormalizada}{RUTA_CUSTOMER_SERVICE}?client_id={Uri.EscapeDataString(clientId)}";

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

            if (respuesta.CodigoEstado == 404)
            {
                _logger.Info(
                    "No se encontraron gestiones de atención al cliente para el cliente",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientId }
                    });
                return new List<CustomerServiceCustomerSupportDto>();
            }

            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            if (respuesta.CodigoEstado < 200 || respuesta.CodigoEstado >= 300)
            {
                _logger.Warning(
                    "Error al consultar customerService desde CustomerSupport",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientId },
                        { CLAVE_LOG_STATUS_CODE, respuesta.CodigoEstado.ToString() },
                        { CLAVE_LOG_MENSAJE, contenidoString }
                    });
                return new List<CustomerServiceCustomerSupportDto>();
            }

            var respuestaWrapper = JsonSerializer.Deserialize<CustomerServiceCustomerSupportRespuesta>(
                contenidoString,
                JsonOptions);

            if (respuestaWrapper == null)
            {
                _logger.Warning(
                    "Respuesta nula al consultar customerService desde CustomerSupport",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientId }
                    });
                return new List<CustomerServiceCustomerSupportDto>();
            }

            if (!respuestaWrapper.Status)
            {
                var errorMessage = respuestaWrapper.Error?.Message ?? respuestaWrapper.Message ?? "Error desconocido";
                _logger.Warning(
                    "CustomerSupport retornó status false al consultar customerService",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientId },
                        { CLAVE_LOG_STATUS, respuestaWrapper.Status.ToString() },
                        { CLAVE_LOG_MENSAJE, errorMessage }
                    });
                return new List<CustomerServiceCustomerSupportDto>();
            }

            return respuestaWrapper.Data ?? new List<CustomerServiceCustomerSupportDto>();
        }
        catch (Exception ex)
        {
            var mensaje = ex is JsonException
                ? "Error al deserializar respuesta de customerService desde CustomerSupport"
                : "Error inesperado al consultar customerService desde CustomerSupport";
            _logger.Error(mensaje, ex);
            return new List<CustomerServiceCustomerSupportDto>();
            var baseNormalizada = ConstruccionLlamadaExterna.NormalizarBaseUrl(baseUrl);
            var rutaYQuery = $"{RutaCustomerService}?client_id={Uri.EscapeDataString(clientId)}";
            var request = ConstruccionLlamadaExterna.CrearRequestGetConBearer(baseNormalizada, rutaYQuery, token);
            var respuesta = await _clienteHttpExterno.EjecutarAsync(request, cancellationToken);

            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            if (respuesta.CodigoEstado >= 200 && respuesta.CodigoEstado < 300)
            {
                return new ObtenerCustomerServiceCustomerSupportResultado(
                    true,
                    "Customer service obtenido exitosamente",
                    contenidoString);
            }

            _logger.Warning(
                "Error al consultar customerService desde CustomerSupport",
                new Dictionary<string, string>
                {
                    { ClaveLogClientId, clientId },
                    { ClaveLogStatusCode, respuesta.CodigoEstado.ToString() },
                    { ClaveLogMensaje, contenidoString.Length > 200 ? contenidoString[..200] + "..." : contenidoString }
                });
            return new ObtenerCustomerServiceCustomerSupportResultado(
                false,
                $"Código de estado: {respuesta.CodigoEstado}",
                contenidoString);
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error inesperado al consultar customerService desde CustomerSupport",
                ex,
                new Dictionary<string, string> { { ClaveLogClientId, clientId }, { ClaveLogMensaje, ex.Message } });
            return new ObtenerCustomerServiceCustomerSupportResultado(
                false,
                ex.Message,
                string.Empty);
        }
    }
}
