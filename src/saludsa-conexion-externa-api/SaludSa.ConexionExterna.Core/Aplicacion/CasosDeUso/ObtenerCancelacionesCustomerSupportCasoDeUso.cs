using System.Text.Json;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.ConexionExterna.Core.Aplicacion;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene cancelaciones desde CustomerSupport API
/// </summary>
public class ObtenerCancelacionesCustomerSupportCasoDeUso : IObtenerCancelacionesCustomerSupportCasoDeUso
{
    /// <summary>Path y query de cancelaciones (se concatena a la BaseUrl obtenida de Key Vault).</summary>
    private const string RUTA_CANCELACIONES = "api/CustomerSupport/cancellation";

    private readonly IClienteHttpExterno _clienteHttpExterno;
    private readonly IOptions<CustomerSupportClienteOptions> _opcionesCustomerSupport;
    private readonly IAffinityClientePort _affinityCliente;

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
        IAffinityClientePort affinityCliente)
    {
        _clienteHttpExterno = clienteHttpExterno ?? throw new ArgumentNullException(nameof(clienteHttpExterno));
        _opcionesCustomerSupport = opcionesCustomerSupport ?? throw new ArgumentNullException(nameof(opcionesCustomerSupport));
        _affinityCliente = affinityCliente ?? throw new ArgumentNullException(nameof(affinityCliente));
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
            string token;
            try
            {
                token = await _affinityCliente.AutenticarAsync(cancellationToken);
            }
            catch (Exception authEx)
            {
                throw new InvalidOperationException(
                    "Error al autenticar con Affinity para obtener cancelaciones.",
                    authEx);
            }

            var baseNormalizada = ConstruccionLlamadaExterna.NormalizarBaseUrl(baseUrl);
            var rutaYQuery = $"{RUTA_CANCELACIONES}?client_id={Uri.EscapeDataString(clientId)}";
            var request = ConstruccionLlamadaExterna.CrearRequestGetConBearer(
                baseNormalizada, rutaYQuery, token);
            var respuesta = await _clienteHttpExterno.EjecutarAsync(request, cancellationToken);

            // Validar código de estado
            if (respuesta.CodigoEstado == 404)
            {
                return new List<CancelacionCustomerSupportDto>();
            }

            // Deserializar la respuesta
            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            if (respuesta.CodigoEstado < 200 || respuesta.CodigoEstado >= 300)
            {
                return new List<CancelacionCustomerSupportDto>();
            }

            var respuestaWrapper = JsonSerializer.Deserialize<CancelacionesCustomerSupportRespuesta>(
                contenidoString,
                JsonOptions);

            // Validar que la respuesta sea exitosa
            if (respuestaWrapper == null)
            {
                return new List<CancelacionCustomerSupportDto>();
            }

            if (!respuestaWrapper.Status)
            {
                return new List<CancelacionCustomerSupportDto>();
            }

            // Retornar los datos del campo data o lista vacía si es null
            return respuestaWrapper.Data ?? new List<CancelacionCustomerSupportDto>();
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                "Error al deserializar respuesta de cancelaciones desde CustomerSupport.",
                ex);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Error inesperado al consultar cancelaciones desde CustomerSupport.",
                ex);
        }
    }
}
