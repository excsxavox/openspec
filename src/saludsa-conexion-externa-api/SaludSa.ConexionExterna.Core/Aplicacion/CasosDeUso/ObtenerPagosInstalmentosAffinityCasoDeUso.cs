using System.Text.Json;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene pagos e instalmentos desde Affinity API
/// </summary>
public class ObtenerPagosInstalmentosAffinityCasoDeUso : IObtenerPagosInstalmentosAffinityCasoDeUso
{
    private const string CLAVE_LOG_ID_CONTRATO = "IdContrato";
    private const string CLAVE_LOG_MENSAJE = "Mensaje";
    private const string CLAVE_LOG_STATUS_CODE = "StatusCode";
    private const string CLAVE_LOG_STATUS = "Status";

    private readonly IClienteHttpExterno _clienteHttpExterno;
    private readonly IOptions<AffinityClienteOptions> _opcionesAffinity;
    private readonly IAffinityClientePort _affinityCliente;
    private readonly ILoggerPort _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
        // No usar PropertyNamingPolicy porque la API usa nombres mixtos (Total_paid, total_credit_note, etc.)
    };

    /// <summary>
    /// Inicializa el caso de uso con las dependencias necesarias
    /// </summary>
    public ObtenerPagosInstalmentosAffinityCasoDeUso(
        IClienteHttpExterno clienteHttpExterno,
        IOptions<AffinityClienteOptions> opcionesAffinity,
        IAffinityClientePort affinityCliente,
        ILoggerPort logger)
    {
        _clienteHttpExterno = clienteHttpExterno ?? throw new ArgumentNullException(nameof(clienteHttpExterno));
        _opcionesAffinity = opcionesAffinity ?? throw new ArgumentNullException(nameof(opcionesAffinity));
        _affinityCliente = affinityCliente ?? throw new ArgumentNullException(nameof(affinityCliente));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la obtención de pagos e instalmentos desde Affinity API
    /// </summary>
    public async Task<PagosInstalmentosAffinityDto?> EjecutarAsync(
        string idContrato,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idContrato))
        {
            _logger.Warning(
                "Se intentó consultar pagos con ID de contrato vacío",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_CONTRATO, "null o vacío" }
                });
            return null;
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
                    "Error al autenticar con Affinity para obtener pagos",
                    authEx,
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_ID_CONTRATO, idContrato },
                        { CLAVE_LOG_MENSAJE, authEx.Message }
                    });
                return null;
            }

            // Construir la URL completa de Affinity
            var baseUrl = _opcionesAffinity.Value.BaseUrl;
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                throw new InvalidOperationException(
                    "AffinityClienteOptions.BaseUrl no está configurado. " +
                    "Debe venir de Key Vault: Affinity--BaseUrl");
            }

            var normalizedUrl = baseUrl.TrimEnd();
            if (!normalizedUrl.EndsWith('/'))
            {
                normalizedUrl += '/';
            }

            var urlCompleta = $"{normalizedUrl}api/sales/PaymentInstallments/{idContrato}";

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
                    "No se encontraron pagos para el contrato",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_ID_CONTRATO, idContrato }
                    });
                return null;
            }

            // Deserializar la respuesta con el wrapper
            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            if (respuesta.CodigoEstado < 200 || respuesta.CodigoEstado >= 300)
            {
                _logger.Warning(
                    "Error al consultar pagos desde Affinity",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_ID_CONTRATO, idContrato },
                        { CLAVE_LOG_STATUS_CODE, respuesta.CodigoEstado.ToString() },
                        { CLAVE_LOG_MENSAJE, contenidoString }
                    });
                return null;
            }
            var respuestaWrapper = JsonSerializer.Deserialize<PagosInstalmentosAffinityRespuesta>(
                contenidoString,
                JsonOptions);

            // Validar que la respuesta sea exitosa
            if (respuestaWrapper == null)
            {
                _logger.Warning(
                    "Respuesta nula al consultar pagos desde Affinity",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_ID_CONTRATO, idContrato }
                    });
                return null;
            }

            // Si status es false, loguear el error y retornar null
            if (!respuestaWrapper.Status)
            {
                var errorMessage = respuestaWrapper.Error?.Message ?? respuestaWrapper.Message ?? "Error desconocido";
                _logger.Warning(
                    "Affinity retornó status false al consultar pagos",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_ID_CONTRATO, idContrato },
                        { CLAVE_LOG_STATUS, respuestaWrapper.Status.ToString() },
                        { CLAVE_LOG_MENSAJE, errorMessage }
                    });
                return null;
            }

            // Retornar los datos del campo data
            return respuestaWrapper.Data;
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("BaseUrl no está configurado"))
        {
            throw;
        }
        catch (JsonException ex)
        {
            _logger.Error(
                "Error al deserializar respuesta de pagos desde Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_CONTRATO, idContrato },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return null;
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error inesperado al consultar pagos desde Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_CONTRATO, idContrato },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return null;
        }
    }
}
