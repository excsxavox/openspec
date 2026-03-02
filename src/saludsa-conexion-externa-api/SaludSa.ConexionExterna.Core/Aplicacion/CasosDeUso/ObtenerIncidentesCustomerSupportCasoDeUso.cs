using System.Text.Json;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene incidentes desde CustomerSupport API (endpoint /api/CustomerSupport/incident)
/// </summary>
public class ObtenerIncidentesCustomerSupportCasoDeUso : IObtenerIncidentesCustomerSupportCasoDeUso
{
    /// <summary>Ruta del endpoint de incidentes (se concatena a la BaseUrl de CustomerSupport).</summary>
    private const string RUTA_INCIDENTES = "api/CustomerSupport/incident";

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
    public ObtenerIncidentesCustomerSupportCasoDeUso(
        IClienteHttpExterno clienteHttpExterno,
        IOptions<CustomerSupportClienteOptions> opcionesCustomerSupport,
        IAffinityClientePort affinityCliente)
    {
        _clienteHttpExterno = clienteHttpExterno ?? throw new ArgumentNullException(nameof(clienteHttpExterno));
        _opcionesCustomerSupport = opcionesCustomerSupport ?? throw new ArgumentNullException(nameof(opcionesCustomerSupport));
        _affinityCliente = affinityCliente ?? throw new ArgumentNullException(nameof(affinityCliente));
    }

    /// <summary>
    /// Ejecuta la obtención de incidentes desde CustomerSupport API
    /// </summary>
    /// <param name="clientId">ID del cliente para filtrar los incidentes</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de incidentes o lista vacía si hay error</returns>
    public async Task<List<IncidenteCustomerSupportDto>> EjecutarAsync(
        string clientId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(clientId))
        {
            throw new ArgumentException("El client_id es requerido", nameof(clientId));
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

            var urlCompleta = $"{baseNormalizada}{RUTA_INCIDENTES}?client_id={Uri.EscapeDataString(clientId)}";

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
                return new List<IncidenteCustomerSupportDto>();
            }

            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            if (respuesta.CodigoEstado < 200 || respuesta.CodigoEstado >= 300)
            {
                return new List<IncidenteCustomerSupportDto>();
            }

            var respuestaWrapper = JsonSerializer.Deserialize<IncidentesCustomerSupportRespuesta>(
                contenidoString,
                JsonOptions);

            if (respuestaWrapper == null)
            {
                return new List<IncidenteCustomerSupportDto>();
            }

            if (!respuestaWrapper.Status)
            {
                return new List<IncidenteCustomerSupportDto>();
            }

            return respuestaWrapper.Data ?? new List<IncidenteCustomerSupportDto>();
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                "Error al deserializar respuesta de incidentes desde CustomerSupport.",
                ex);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Error inesperado al consultar incidentes desde CustomerSupport.",
                ex);
        }
    }
}
