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
            _logger.Warning(
                "Se intentó consultar control de calidad con client_id vacío",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, "null o vacío" }
                });
            return new List<ControlCalidadCustomerSupportDto>();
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
            string token;
            try
            {
                token = await _affinityCliente.AutenticarAsync(cancellationToken);
            }
            catch (Exception authEx)
            {
                _logger.Error("Error al autenticar con Affinity para obtener control de calidad", authEx);
                return new List<ControlCalidadCustomerSupportDto>();
            }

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

            if (respuesta.CodigoEstado == 404)
            {
                _logger.Info(
                    "No se encontraron registros de control de calidad para el cliente",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientId }
                    });
                return new List<ControlCalidadCustomerSupportDto>();
            }

            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            if (respuesta.CodigoEstado < 200 || respuesta.CodigoEstado >= 300)
            {
                _logger.Warning(
                    "Error al consultar control de calidad desde CustomerSupport",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientId },
                        { CLAVE_LOG_STATUS_CODE, respuesta.CodigoEstado.ToString() },
                        { CLAVE_LOG_MENSAJE, contenidoString }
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

            return respuestaWrapper.Data ?? new List<ControlCalidadCustomerSupportDto>();
        }
        catch (JsonException ex)
        {
            _logger.Error("Error al deserializar respuesta de control de calidad desde CustomerSupport", ex);
            return new List<ControlCalidadCustomerSupportDto>();
        }
        catch (Exception ex)
        {
            _logger.Error("Error inesperado al consultar control de calidad desde CustomerSupport", ex);
            return new List<ControlCalidadCustomerSupportDto>();
        }
    }
}
