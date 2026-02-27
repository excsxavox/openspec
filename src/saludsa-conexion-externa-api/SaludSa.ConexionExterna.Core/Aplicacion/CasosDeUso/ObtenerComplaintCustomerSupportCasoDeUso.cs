using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene complaint desde CustomerSupport API (GET api/CustomerSupport/complaint/{id}).
/// La llamada se hace desde Conexión Externa al servicio externo con BaseUrl de CustomerSupport.
/// El id en la ruta corresponde al identificador del cliente (idAffinity).
/// </summary>
public class ObtenerComplaintCustomerSupportCasoDeUso : IObtenerComplaintCustomerSupportCasoDeUso
{
    private const string ClaveLogId = "Id";
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogStatusCode = "StatusCode";

    /// <summary>Ruta base del endpoint (se concatena id: api/CustomerSupport/complaint/{id}).</summary>
    private const string RutaComplaint = "api/CustomerSupport/complaint";

    private readonly IClienteHttpExterno _clienteHttpExterno;
    private readonly IOptions<CustomerSupportClienteOptions> _opcionesCustomerSupport;
    private readonly IAffinityClientePort _affinityCliente;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el caso de uso con las dependencias necesarias
    /// </summary>
    public ObtenerComplaintCustomerSupportCasoDeUso(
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
    /// Ejecuta la obtención de complaint desde CustomerSupport API
    /// </summary>
    /// <param name="id">ID del cliente en la ruta (idAffinity, ej. 1045014)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado con Exito, Mensaje y Contenido (cuerpo de la respuesta)</returns>
    public async Task<ObtenerComplaintCustomerSupportResultado> EjecutarAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            _logger.Warning(
                "Se intentó consultar complaint con id vacío",
                new Dictionary<string, string> { { ClaveLogId, "null o vacío" } });
            return new ObtenerComplaintCustomerSupportResultado(false, "id es requerido", string.Empty);
        }

        var baseUrl = _opcionesCustomerSupport.Value.BaseUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException(
                "CustomerSupportClienteOptions.BaseUrl no está configurado. Debe venir de Key Vault: CustomerSupport--BaseUrl");
        }

        try
        {
            var token = await _affinityCliente.AutenticarAsync(cancellationToken);
            var baseNormalizada = ConstruccionLlamadaExterna.NormalizarBaseUrl(baseUrl);
            var rutaConId = $"{RutaComplaint}/{Uri.EscapeDataString(id)}";
            var request = ConstruccionLlamadaExterna.CrearRequestGetConBearer(baseNormalizada, rutaConId, token);
            var respuesta = await _clienteHttpExterno.EjecutarAsync(request, cancellationToken);

            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            if (respuesta.CodigoEstado >= 200 && respuesta.CodigoEstado < 300)
            {
                return new ObtenerComplaintCustomerSupportResultado(
                    true,
                    "Complaint obtenido exitosamente",
                    contenidoString);
            }

            _logger.Warning(
                "Error al consultar complaint desde CustomerSupport",
                new Dictionary<string, string>
                {
                    { ClaveLogId, id },
                    { ClaveLogStatusCode, respuesta.CodigoEstado.ToString() },
                    { ClaveLogMensaje, contenidoString.Length > 200 ? contenidoString[..200] + "..." : contenidoString }
                });
            return new ObtenerComplaintCustomerSupportResultado(
                false,
                $"Código de estado: {respuesta.CodigoEstado}",
                contenidoString);
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error inesperado al consultar complaint desde CustomerSupport",
                ex,
                new Dictionary<string, string> { { ClaveLogId, id }, { ClaveLogMensaje, ex.Message } });
            return new ObtenerComplaintCustomerSupportResultado(
                false,
                ex.Message,
                string.Empty);
        }
    }
}
