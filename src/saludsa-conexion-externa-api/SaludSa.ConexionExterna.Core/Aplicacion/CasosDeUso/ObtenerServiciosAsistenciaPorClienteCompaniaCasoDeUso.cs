using Microsoft.Extensions.Options;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene servicios de asistencia por cliente y compañía desde CustomerSupport API (getAssistanceServicesByClientCompany)
/// </summary>
public class ObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso : IObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso
{
    private const string ClaveLogClientIdentification = "ClientIdentification";
    private const string ClaveLogAssistanceCompanyId = "AssistanceCompanyId";
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogStatusCode = "StatusCode";

    /// <summary>Ruta y query de getAssistanceServicesByClientCompany (se concatena a la BaseUrl de CustomerSupport).</summary>
    private const string RutaGetAssistanceServices = "api/CustomerSupport/getAssistanceServicesByClientCompany";

    private static readonly IReadOnlyDictionary<string, string> EncabezadoAcceptTextPlain = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { "Accept", "text/plain" }
    };

    private readonly IClienteHttpExterno _clienteHttpExterno;
    private readonly IOptions<CustomerSupportClienteOptions> _opcionesCustomerSupport;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el caso de uso con las dependencias necesarias
    /// </summary>
    public ObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso(
        IClienteHttpExterno clienteHttpExterno,
        IOptions<CustomerSupportClienteOptions> opcionesCustomerSupport,
        ILoggerPort logger)
    {
        _clienteHttpExterno = clienteHttpExterno ?? throw new ArgumentNullException(nameof(clienteHttpExterno));
        _opcionesCustomerSupport = opcionesCustomerSupport ?? throw new ArgumentNullException(nameof(opcionesCustomerSupport));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la obtención de servicios de asistencia desde CustomerSupport API
    /// </summary>
    /// <param name="solicitud">Tupla (ClientIdentification, AssistanceCompanyId)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado con Exito, Mensaje y Contenido (cuerpo de la respuesta)</returns>
    public async Task<ObtenerServiciosAsistenciaPorClienteCompaniaResultado> EjecutarAsync(
        (string ClientIdentification, string AssistanceCompanyId) solicitud,
        CancellationToken cancellationToken = default)
    {
        var (clientIdentification, assistanceCompanyId) = solicitud;

        if (string.IsNullOrWhiteSpace(clientIdentification) || string.IsNullOrWhiteSpace(assistanceCompanyId))
        {
            _logger.Warning(
                "Se intentó consultar servicios de asistencia con parámetros vacíos",
                new Dictionary<string, string>
                {
                    { ClaveLogClientIdentification, clientIdentification ?? "null" },
                    { ClaveLogAssistanceCompanyId, assistanceCompanyId ?? "null" }
                });
            return new ObtenerServiciosAsistenciaPorClienteCompaniaResultado(
                false,
                "client_identification y assistance_company_id son requeridos",
                string.Empty);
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
            var baseNormalizada = ConstruccionLlamadaExterna.NormalizarBaseUrl(baseUrl);
            var rutaYQuery = $"{RutaGetAssistanceServices}?clientIdentification={Uri.EscapeDataString(clientIdentification)}&assistanceCompanyId={Uri.EscapeDataString(assistanceCompanyId)}";
            var request = ConstruccionLlamadaExterna.CrearRequestGetSinBearer(
                baseNormalizada,
                rutaYQuery,
                EncabezadoAcceptTextPlain);

            var respuesta = await _clienteHttpExterno.EjecutarAsync(request, cancellationToken);
            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            if (respuesta.CodigoEstado >= 200 && respuesta.CodigoEstado < 300)
            {
                return new ObtenerServiciosAsistenciaPorClienteCompaniaResultado(
                    true,
                    "Servicios de asistencia obtenidos exitosamente",
                    contenidoString);
            }

            _logger.Warning(
                "Error al consultar servicios de asistencia desde CustomerSupport",
                new Dictionary<string, string>
                {
                    { ClaveLogClientIdentification, clientIdentification },
                    { ClaveLogAssistanceCompanyId, assistanceCompanyId },
                    { ClaveLogStatusCode, respuesta.CodigoEstado.ToString() },
                    { ClaveLogMensaje, contenidoString }
                });
            return new ObtenerServiciosAsistenciaPorClienteCompaniaResultado(
                false,
                $"El servicio externo respondió con código {respuesta.CodigoEstado}",
                contenidoString);
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error inesperado al consultar servicios de asistencia desde CustomerSupport",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogClientIdentification, clientIdentification },
                    { ClaveLogAssistanceCompanyId, assistanceCompanyId },
                    { ClaveLogMensaje, ex.Message }
                });
            return new ObtenerServiciosAsistenciaPorClienteCompaniaResultado(
                false,
                $"Error al consultar servicios de asistencia: {ex.Message}",
                string.Empty);
        }
    }
}
