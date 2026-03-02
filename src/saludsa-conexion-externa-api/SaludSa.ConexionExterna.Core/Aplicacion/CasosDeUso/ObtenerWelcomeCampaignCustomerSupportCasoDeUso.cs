using System.Text.Json;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.ConexionExterna.Core.Aplicacion;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene gestiones de campaña de bienvenida desde CustomerSupport API (endpoint /api/CustomerSupport/welcomeCampaign)
/// </summary>
public class ObtenerWelcomeCampaignCustomerSupportCasoDeUso : IObtenerWelcomeCampaignCustomerSupportCasoDeUso
{
    /// <summary>Ruta del endpoint de campaña de bienvenida (se concatena a la BaseUrl de CustomerSupport).</summary>
    private const string RUTA_WELCOME_CAMPAIGN = "api/CustomerSupport/welcomeCampaign";

    private readonly IClienteHttpExterno _clienteHttpExterno;
    private readonly IOptions<CustomerSupportClienteOptions> _opcionesCustomerSupport;
    private readonly IAffinityClientePort _affinityCliente;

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
        IAffinityClientePort affinityCliente)
    {
        _clienteHttpExterno = clienteHttpExterno ?? throw new ArgumentNullException(nameof(clienteHttpExterno));
        _opcionesCustomerSupport = opcionesCustomerSupport ?? throw new ArgumentNullException(nameof(opcionesCustomerSupport));
        _affinityCliente = affinityCliente ?? throw new ArgumentNullException(nameof(affinityCliente));
    }

    /// <summary>
    /// Ejecuta la obtención de gestiones de campaña de bienvenida desde CustomerSupport API
    /// </summary>
    /// <param name="clientId">ID del cliente para filtrar las gestiones</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de gestiones de campaña de bienvenida o lista vacía si hay error</returns>
    public async Task<List<WelcomeCampaignCustomerSupportDto>> EjecutarAsync(
        string clientId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(clientId))
        {
            return new List<WelcomeCampaignCustomerSupportDto>();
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
                return new List<WelcomeCampaignCustomerSupportDto>();
            }

            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            if (respuesta.CodigoEstado < 200 || respuesta.CodigoEstado >= 300)
            {
                return new List<WelcomeCampaignCustomerSupportDto>();
            }

            var respuestaWrapper = JsonSerializer.Deserialize<WelcomeCampaignCustomerSupportRespuesta>(
                contenidoString,
                JsonOptions);

            if (respuestaWrapper == null)
            {
                return new List<WelcomeCampaignCustomerSupportDto>();
            }

            if (!respuestaWrapper.Status)
            {
                return new List<WelcomeCampaignCustomerSupportDto>();
            }

            return respuestaWrapper.Data ?? new List<WelcomeCampaignCustomerSupportDto>();
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                "Error al deserializar respuesta de welcomeCampaign desde CustomerSupport.",
                ex);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Error inesperado al consultar welcomeCampaign desde CustomerSupport.",
                ex);
        }
    }
}
