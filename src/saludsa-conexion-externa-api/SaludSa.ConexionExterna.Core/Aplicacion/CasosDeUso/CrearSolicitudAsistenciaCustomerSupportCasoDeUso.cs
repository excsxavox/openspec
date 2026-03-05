using System.Text.Json;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.ConexionExterna.Core.Aplicacion;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que crea una solicitud de asistencia en CustomerSupport API (POST api/CustomerSupport/assistanceRequest)
/// </summary>
public class CrearSolicitudAsistenciaCustomerSupportCasoDeUso : ICrearSolicitudAsistenciaCustomerSupportCasoDeUso
{
    private const string RutaAssistanceRequest = "api/CustomerSupport/assistanceRequest";
    private const string ContentTypeJsonPatch = "application/json-patch+json";

    private static readonly IReadOnlyDictionary<string, string> EncabezadoAcceptTextPlain = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { "Accept", "text/plain" }
    };

    private readonly IClienteHttpExterno _clienteHttpExterno;
    private readonly IOptions<CustomerSupportClienteOptions> _opcionesCustomerSupport;
    private readonly IAffinityClientePort _affinityCliente;

    /// <summary>
    /// Inicializa el caso de uso con las dependencias necesarias
    /// </summary>
    public CrearSolicitudAsistenciaCustomerSupportCasoDeUso(
        IClienteHttpExterno clienteHttpExterno,
        IOptions<CustomerSupportClienteOptions> opcionesCustomerSupport,
        IAffinityClientePort affinityCliente)
    {
        _clienteHttpExterno = clienteHttpExterno ?? throw new ArgumentNullException(nameof(clienteHttpExterno));
        _opcionesCustomerSupport = opcionesCustomerSupport ?? throw new ArgumentNullException(nameof(opcionesCustomerSupport));
        _affinityCliente = affinityCliente ?? throw new ArgumentNullException(nameof(affinityCliente));
    }

    /// <summary>
    /// Ejecuta la creación de la solicitud de asistencia en CustomerSupport API
    /// </summary>
    /// <param name="solicitud">Tupla (ContractId, RequestTypeId, UserId)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado con Exito, Mensaje y Contenido (cuerpo de la respuesta)</returns>
    public async Task<CrearSolicitudAsistenciaCustomerSupportResultado> EjecutarAsync(
        (int ContractId, int RequestTypeId, int UserId) solicitud,
        CancellationToken cancellationToken = default)
    {
        var (contractId, requestTypeId, userId) = solicitud;

        if (contractId <= 0 || requestTypeId <= 0 || userId <= 0)
        {
            return new CrearSolicitudAsistenciaCustomerSupportResultado(
                false,
                "contract_id, request_type_id y user_id son requeridos y deben ser mayores a 0",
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
            var token = await _affinityCliente.AutenticarAsync(cancellationToken);
            var baseNormalizada = ConstruccionLlamadaExterna.NormalizarBaseUrl(baseUrl);
            var urlCompleta = baseNormalizada + RutaAssistanceRequest.TrimStart('/');

            var body = new
            {
                contract_id = contractId,
                request_type_id = requestTypeId,
                user_id = userId
            };
            var cuerpoJson = JsonSerializer.Serialize(body);

            var encabezados = new Dictionary<string, string>(EncabezadoAcceptTextPlain)
            {
                { "Authorization", $"Bearer {token}" },
                { "Content-Type", ContentTypeJsonPatch }
            };

            var request = new LlamadaExternaRequest
            {
                Url = urlCompleta,
                Metodo = "POST",
                Cuerpo = cuerpoJson,
                ContentType = ContentTypeJsonPatch,
                Encabezados = encabezados,
                TimeoutSegundos = 30
            };

            var respuesta = await _clienteHttpExterno.EjecutarAsync(request, cancellationToken);
            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            if (respuesta.CodigoEstado >= 200 && respuesta.CodigoEstado < 300)
            {
                return new CrearSolicitudAsistenciaCustomerSupportResultado(
                    true,
                    "Solicitud de asistencia creada exitosamente",
                    contenidoString);
            }

            return new CrearSolicitudAsistenciaCustomerSupportResultado(
                false,
                $"El servicio externo respondió con código {respuesta.CodigoEstado}",
                contenidoString);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Error inesperado al crear solicitud de asistencia en CustomerSupport.",
                ex);
        }
    }
}
