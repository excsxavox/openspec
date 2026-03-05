using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.ConexionExterna.Core.Aplicacion;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene servicios de asistencia por cliente y compañía desde CustomerSupport API (getAssistanceServicesByClientCompany)
/// </summary>
public class ObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso : IObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso
{
    /// <summary>Ruta y query de getAssistanceServicesByClientCompany (se concatena a la BaseUrl de CustomerSupport).</summary>
    private const string RutaGetAssistanceServices = "api/CustomerSupport/getAssistanceServicesByClientCompany";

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
    public ObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso(
        IClienteHttpExterno clienteHttpExterno,
        IOptions<CustomerSupportClienteOptions> opcionesCustomerSupport,
        IAffinityClientePort affinityCliente)
    {
        _clienteHttpExterno = clienteHttpExterno ?? throw new ArgumentNullException(nameof(clienteHttpExterno));
        _opcionesCustomerSupport = opcionesCustomerSupport ?? throw new ArgumentNullException(nameof(opcionesCustomerSupport));
        _affinityCliente = affinityCliente ?? throw new ArgumentNullException(nameof(affinityCliente));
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
            var token = await _affinityCliente.AutenticarAsync(cancellationToken);
            var baseNormalizada = ConstruccionLlamadaExterna.NormalizarBaseUrl(baseUrl);
            var rutaYQuery = $"{RutaGetAssistanceServices}?clientIdentification={Uri.EscapeDataString(clientIdentification)}&assistanceCompanyId={Uri.EscapeDataString(assistanceCompanyId)}";
            var request = ConstruccionLlamadaExterna.CrearRequestGetConBearer(
                baseNormalizada,
                rutaYQuery,
                token,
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

            return new ObtenerServiciosAsistenciaPorClienteCompaniaResultado(
                false,
                $"El servicio externo respondió con código {respuesta.CodigoEstado}",
                contenidoString);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Error inesperado al consultar servicios de asistencia desde CustomerSupport.",
                ex);
        }
    }
}
