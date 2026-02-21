using System.Text.Json;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene cancelaciones desde CustomerSupport API
/// </summary>
public class ObtenerCancelacionesCustomerSupportCasoDeUso : IObtenerCancelacionesCustomerSupportCasoDeUso
{
    private const string CLAVE_LOG_CLIENT_ID = "ClientId";
    private const string CLAVE_LOG_MENSAJE = "Mensaje";
    private const string CLAVE_LOG_STATUS_CODE = "StatusCode";
    private const string CLAVE_LOG_STATUS = "Status";

    /// <summary>Path y query de cancelaciones (se concatena a la BaseUrl obtenida de Key Vault).</summary>
    private const string RUTA_CANCELACIONES = "api/CustomerSupport/cancellation";

    private readonly IClienteHttpExterno _clienteHttpExterno;
    private readonly IOptions<CustomerSupportClienteOptions> _opcionesCustomerSupport;
    private readonly IAffinityClientePort _affinityCliente;
    private readonly ILoggerPort _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
        // No usar PropertyNamingPolicy porque la API usa nombres mixtos (snake_case y camelCase)
    };

    /// <summary>
    /// Inicializa el caso de uso con las dependencias necesarias
    /// </summary>
    public ObtenerCancelacionesCustomerSupportCasoDeUso(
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
    /// Ejecuta la obtención de cancelaciones desde CustomerSupport API
    /// </summary>
    /// <param name="clientId">ID del cliente para filtrar las cancelaciones</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de cancelaciones o lista vacía si hay error</returns>
    public async Task<List<CancelacionCustomerSupportDto>> EjecutarAsync(
        string clientId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(clientId))
        {
            _logger.Warning(
                "Se intentó consultar cancelaciones con client_id vacío",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, "null o vacío" }
                });
            return new List<CancelacionCustomerSupportDto>();
        }

        // Validar configuración antes de intentar cualquier operación (fail-fast)
        var baseUrl = _opcionesCustomerSupport.Value.BaseUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException(
                "CustomerSupportClienteOptions.BaseUrl no está configurado. " +
                "Debe venir de Key Vault: CustomerSupport--BaseUrl");
        }

        try
        {
            // Obtener el token de Affinity antes de hacer la petición
            string token;
            try
            {
                token = await _affinityCliente.AutenticarAsync(cancellationToken);
            }
            catch (Exception authEx)
            {
                _logger.Error(
                    "Error al autenticar con Affinity para obtener cancelaciones",
                    authEx,
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientId },
                        { CLAVE_LOG_MENSAJE, authEx.Message }
                    });
                return new List<CancelacionCustomerSupportDto>();
            }

            // Solo la base viene de Key Vault; el path y la query se arman aquí

            var baseNormalizada = baseUrl.TrimEnd();
            if (!baseNormalizada.EndsWith('/'))
            {
                baseNormalizada += '/';
            }

            var urlCompleta = $"{baseNormalizada}{RUTA_CANCELACIONES}?client_id={Uri.EscapeDataString(clientId)}";

            // Preparar encabezados con el token Bearer
            var encabezados = new Dictionary<string, string>
            {
                { "Authorization", $"Bearer {token}" }
            };

            // Ejecutar la llamada mediante el cliente HTTP externo
            var request = new LlamadaExternaRequest
            {
                Url = urlCompleta,
                Metodo = "GET",
                Encabezados = encabezados,
                TimeoutSegundos = 30
            };

            var respuesta = await _clienteHttpExterno.EjecutarAsync(request, cancellationToken);

            // Validar código de estado
            if (respuesta.CodigoEstado == 404)
            {
                _logger.Info(
                    "No se encontraron cancelaciones para el cliente",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientId }
                    });
                return new List<CancelacionCustomerSupportDto>();
            }

            // Deserializar la respuesta
            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            if (respuesta.CodigoEstado < 200 || respuesta.CodigoEstado >= 300)
            {
                _logger.Warning(
                    "Error al consultar cancelaciones desde CustomerSupport",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientId },
                        { CLAVE_LOG_STATUS_CODE, respuesta.CodigoEstado.ToString() },
                        { CLAVE_LOG_MENSAJE, contenidoString }
                    });
                return new List<CancelacionCustomerSupportDto>();
            }

            var respuestaWrapper = JsonSerializer.Deserialize<CancelacionesCustomerSupportRespuesta>(
                contenidoString,
                JsonOptions);

            // Validar que la respuesta sea exitosa
            if (respuestaWrapper == null)
            {
                _logger.Warning(
                    "Respuesta nula al consultar cancelaciones desde CustomerSupport",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientId }
                    });
                return new List<CancelacionCustomerSupportDto>();
            }

            // Si status es false, loguear el error y retornar lista vacía
            if (!respuestaWrapper.Status)
            {
                var errorMessage = respuestaWrapper.Error?.Message ?? respuestaWrapper.Message ?? "Error desconocido";
                _logger.Warning(
                    "CustomerSupport retornó status false al consultar cancelaciones",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientId },
                        { CLAVE_LOG_STATUS, respuestaWrapper.Status.ToString() },
                        { CLAVE_LOG_MENSAJE, errorMessage }
                    });
                return new List<CancelacionCustomerSupportDto>();
            }

            // Retornar los datos del campo data o lista vacía si es null
            return respuestaWrapper.Data ?? new List<CancelacionCustomerSupportDto>();
        }
        catch (JsonException ex)
        {
            _logger.Error(
                "Error al deserializar respuesta de cancelaciones desde CustomerSupport",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, clientId },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return new List<CancelacionCustomerSupportDto>();
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error inesperado al consultar cancelaciones desde CustomerSupport",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, clientId },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return new List<CancelacionCustomerSupportDto>();
        }
    }
}
