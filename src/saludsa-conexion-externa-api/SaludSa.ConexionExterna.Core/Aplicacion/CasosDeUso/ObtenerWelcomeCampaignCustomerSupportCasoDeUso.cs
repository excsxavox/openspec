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
/// Caso de uso que obtiene gestiones de campaña de bienvenida desde CustomerSupport API (endpoint /api/CustomerSupport/welcomeCampaign)
/// </summary>
public class ObtenerWelcomeCampaignCustomerSupportCasoDeUso : IObtenerWelcomeCampaignCustomerSupportCasoDeUso
{
    private const string CLAVE_LOG_CLIENT_ID = "ClientId";
    private const string CLAVE_LOG_MENSAJE = "Mensaje";
    private const string CLAVE_LOG_STATUS_CODE = "StatusCode";
    private const string CLAVE_LOG_STATUS = "Status";

    /// <summary>Ruta del endpoint de campaña de bienvenida (se concatena a la BaseUrl de CustomerSupport).</summary>
    private const string RUTA_WELCOME_CAMPAIGN = "api/CustomerSupport/welcomeCampaign";
/// Caso de uso que obtiene welcome campaign desde CustomerSupport API (GET api/CustomerSupport/welcomeCampaign?client_id=...).
/// La llamada se hace desde Conexión Externa al servicio externo con BaseUrl de CustomerSupport.
/// </summary>
public class ObtenerWelcomeCampaignCustomerSupportCasoDeUso : IObtenerWelcomeCampaignCustomerSupportCasoDeUso
{
    private const string ClaveLogClientId = "ClientId";
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogStatusCode = "StatusCode";

    /// <summary>Ruta del endpoint (se concatena a la BaseUrl de CustomerSupport).</summary>
    private const string RutaWelcomeCampaign = "api/CustomerSupport/welcomeCampaign";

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
    public ObtenerWelcomeCampaignCustomerSupportCasoDeUso(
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
    /// Ejecuta la obtención de gestiones de campaña de bienvenida desde CustomerSupport API
    /// </summary>
    /// <param name="clientId">ID del cliente para filtrar las gestiones</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de gestiones de campaña de bienvenida o lista vacía si hay error</returns>
    public async Task<List<WelcomeCampaignCustomerSupportDto>> EjecutarAsync(
    /// Ejecuta la obtención de welcome campaign desde CustomerSupport API
    /// </summary>
    /// <param name="clientId">ID del cliente (client_id en la URL externa)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado con Exito, Mensaje y Contenido (cuerpo de la respuesta)</returns>
    public async Task<ObtenerWelcomeCampaignCustomerSupportResultado> EjecutarAsync(
        string clientId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(clientId))
        {
            _logger.Warning(
                "Se intentó consultar welcomeCampaign con client_id vacío",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, "null o vacío" }
                });
            return new List<WelcomeCampaignCustomerSupportDto>();
                new Dictionary<string, string> { { ClaveLogClientId, "null o vacío" } });
            return new ObtenerWelcomeCampaignCustomerSupportResultado(false, "client_id es requerido", string.Empty);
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

            var urlCompleta = $"{baseNormalizada}{RUTA_WELCOME_CAMPAIGN}?client_id={Uri.EscapeDataString(clientId)}";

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
                    "No se encontraron gestiones de bienvenida para el cliente",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientId }
                    });
                return new List<WelcomeCampaignCustomerSupportDto>();
            }

            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            if (respuesta.CodigoEstado < 200 || respuesta.CodigoEstado >= 300)
            {
                _logger.Warning(
                    "Error al consultar welcomeCampaign desde CustomerSupport",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientId },
                        { CLAVE_LOG_STATUS_CODE, respuesta.CodigoEstado.ToString() },
                        { CLAVE_LOG_MENSAJE, contenidoString }
                    });
                return new List<WelcomeCampaignCustomerSupportDto>();
            }

            var respuestaWrapper = JsonSerializer.Deserialize<WelcomeCampaignCustomerSupportRespuesta>(
                contenidoString,
                JsonOptions);

            if (respuestaWrapper == null)
            {
                _logger.Warning(
                    "Respuesta nula al consultar welcomeCampaign desde CustomerSupport",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientId }
                    });
                return new List<WelcomeCampaignCustomerSupportDto>();
            }

            if (!respuestaWrapper.Status)
            {
                var errorMessage = respuestaWrapper.Error?.Message ?? respuestaWrapper.Message ?? "Error desconocido";
                _logger.Warning(
                    "CustomerSupport retornó status false al consultar welcomeCampaign",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientId },
                        { CLAVE_LOG_STATUS, respuestaWrapper.Status.ToString() },
                        { CLAVE_LOG_MENSAJE, errorMessage }
                    });
                return new List<WelcomeCampaignCustomerSupportDto>();
            }

            return respuestaWrapper.Data ?? new List<WelcomeCampaignCustomerSupportDto>();
        }
        catch (Exception ex)
        {
            var mensaje = ex is JsonException
                ? "Error al deserializar respuesta de welcomeCampaign desde CustomerSupport"
                : "Error inesperado al consultar welcomeCampaign desde CustomerSupport";
            _logger.Error(mensaje, ex);
            return new List<WelcomeCampaignCustomerSupportDto>();
            var baseNormalizada = ConstruccionLlamadaExterna.NormalizarBaseUrl(baseUrl);
            var rutaYQuery = $"{RutaWelcomeCampaign}?client_id={Uri.EscapeDataString(clientId)}";
            var request = ConstruccionLlamadaExterna.CrearRequestGetConBearer(baseNormalizada, rutaYQuery, token);
            var respuesta = await _clienteHttpExterno.EjecutarAsync(request, cancellationToken);

            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            if (respuesta.CodigoEstado >= 200 && respuesta.CodigoEstado < 300)
            {
                return new ObtenerWelcomeCampaignCustomerSupportResultado(
                    true,
                    "Welcome campaign obtenido exitosamente",
                    contenidoString);
            }

            _logger.Warning(
                "Error al consultar welcomeCampaign desde CustomerSupport",
                new Dictionary<string, string>
                {
                    { ClaveLogClientId, clientId },
                    { ClaveLogStatusCode, respuesta.CodigoEstado.ToString() },
                    { ClaveLogMensaje, contenidoString.Length > 200 ? contenidoString[..200] + "..." : contenidoString }
                });
            return new ObtenerWelcomeCampaignCustomerSupportResultado(
                false,
                $"Código de estado: {respuesta.CodigoEstado}",
                contenidoString);
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error inesperado al consultar welcomeCampaign desde CustomerSupport",
                ex,
                new Dictionary<string, string> { { ClaveLogClientId, clientId }, { ClaveLogMensaje, ex.Message } });
            return new ObtenerWelcomeCampaignCustomerSupportResultado(
                false,
                ex.Message,
                string.Empty);
        }
    }
}
