using System.Text.Json;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que genera un requerimiento en Affinity API
/// </summary>
public class GenerarRequerimientoAffinityCasoDeUso : IGenerarRequerimientoAffinityCasoDeUso
{
    private const string CLAVE_LOG_COMPANY_ID = "CompanyId";
    private const string CLAVE_LOG_IDENTIFICACION = "Identificacion";
    private const string CLAVE_LOG_CLIENT_ID = "ClientId";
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
    };

    /// <summary>
    /// Inicializa el caso de uso con las dependencias necesarias
    /// </summary>
    public GenerarRequerimientoAffinityCasoDeUso(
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
    /// Ejecuta la generación de requerimiento en Affinity API
    /// </summary>
    public async Task<GenerarRequerimientoAffinityDto?> EjecutarAsync(
        GenerarRequerimientoAffinityRequest solicitud,
        CancellationToken cancellationToken = default)
    {
        // Validar campos requeridos
        if (solicitud.CompanyId <= 0)
        {
            _logger.Warning(
                "Se intentó generar requerimiento con company_id inválido",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_COMPANY_ID, solicitud.CompanyId.ToString() }
                });
            return null;
        }

        if (string.IsNullOrWhiteSpace(solicitud.Identification))
        {
            _logger.Warning(
                "Se intentó generar requerimiento con identificación vacía",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_IDENTIFICACION, "null o vacío" }
                });
            return null;
        }

        if (solicitud.ClientId <= 0)
        {
            _logger.Warning(
                "Se intentó generar requerimiento con client_id inválido",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, solicitud.ClientId.ToString() }
                });
            return null;
        }

        if (string.IsNullOrWhiteSpace(solicitud.RequesterTypeId))
        {
            _logger.Warning(
                "Se intentó generar requerimiento con requester_type_id vacío",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_MENSAJE, "requester_type_id null o vacío" }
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
                    "Error al autenticar con Affinity para generar requerimiento",
                    authEx,
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_COMPANY_ID, solicitud.CompanyId.ToString() },
                        { CLAVE_LOG_IDENTIFICACION, solicitud.Identification },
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

            var urlCompleta = $"{normalizedUrl}CustomerSupport/requirement";

            // Serializar el cuerpo de la solicitud
            var cuerpoJson = JsonSerializer.Serialize(solicitud, JsonOptions);

            // Preparar encabezados con el token Bearer
            var encabezados = new Dictionary<string, string>
            {
                { "Authorization", $"Bearer {token}" }
            };

            // Ejecutar la llamada mediante el cliente HTTP externo
            var request = new LlamadaExternaRequest
            {
                Url = urlCompleta,
                Metodo = "POST",
                Cuerpo = cuerpoJson,
                ContentType = "application/json",
                Encabezados = encabezados,
                TimeoutSegundos = 30
            };

            var respuesta = await _clienteHttpExterno.EjecutarAsync(request, cancellationToken);

            // Deserializar la respuesta con el wrapper
            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            if (respuesta.CodigoEstado < 200 || respuesta.CodigoEstado >= 300)
            {
                _logger.Warning(
                    "Error al generar requerimiento en Affinity",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_COMPANY_ID, solicitud.CompanyId.ToString() },
                        { CLAVE_LOG_IDENTIFICACION, solicitud.Identification },
                        { CLAVE_LOG_CLIENT_ID, solicitud.ClientId.ToString() },
                        { CLAVE_LOG_STATUS_CODE, respuesta.CodigoEstado.ToString() },
                        { CLAVE_LOG_MENSAJE, contenidoString }
                    });
                return null;
            }

            var respuestaWrapper = JsonSerializer.Deserialize<GenerarRequerimientoAffinityRespuesta>(
                contenidoString,
                JsonOptions);

            // Validar que la respuesta sea exitosa
            if (respuestaWrapper == null)
            {
                _logger.Warning(
                    "Respuesta nula al generar requerimiento en Affinity",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_COMPANY_ID, solicitud.CompanyId.ToString() },
                        { CLAVE_LOG_IDENTIFICACION, solicitud.Identification },
                        { CLAVE_LOG_CLIENT_ID, solicitud.ClientId.ToString() }
                    });
                return null;
            }

            // Si status es false, loguear el error y retornar null
            if (!respuestaWrapper.Status)
            {
                var errorMessage = respuestaWrapper.Error?.Message ?? respuestaWrapper.Message ?? "Error desconocido";
                _logger.Warning(
                    "Affinity retornó status false al generar requerimiento",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_COMPANY_ID, solicitud.CompanyId.ToString() },
                        { CLAVE_LOG_IDENTIFICACION, solicitud.Identification },
                        { CLAVE_LOG_CLIENT_ID, solicitud.ClientId.ToString() },
                        { CLAVE_LOG_STATUS, respuestaWrapper.Status.ToString() },
                        { CLAVE_LOG_MENSAJE, errorMessage }
                    });
                return null;
            }

            // Retornar los datos del campo data
            return respuestaWrapper.Data;
        }
        catch (JsonException ex)
        {
            _logger.Error(
                "Error al deserializar respuesta de generación de requerimiento desde Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_COMPANY_ID, solicitud.CompanyId.ToString() },
                    { CLAVE_LOG_IDENTIFICACION, solicitud.Identification },
                    { CLAVE_LOG_CLIENT_ID, solicitud.ClientId.ToString() },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return null;
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error inesperado al generar requerimiento en Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_COMPANY_ID, solicitud.CompanyId.ToString() },
                    { CLAVE_LOG_IDENTIFICACION, solicitud.Identification },
                    { CLAVE_LOG_CLIENT_ID, solicitud.ClientId.ToString() },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return null;
        }
    }
}
