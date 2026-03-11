using System.Text.Json;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene pagos e instalmentos desde Affinity API
/// </summary>
public class ObtenerPagosInstalmentosAffinityCasoDeUso : IObtenerPagosInstalmentosAffinityCasoDeUso
{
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
                _logger.Error("Error al autenticar con Affinity para obtener pagos", authEx);
                return null;
            }

            var baseUrl = _opcionesAffinity.Value.BaseUrl;
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                throw new InvalidOperationException(
                    "AffinityClienteOptions.BaseUrl no está configurado. " +
                    "Debe venir de Key Vault: Affinity--BaseUrl");
            }

            var baseNormalizada = ConstruccionLlamadaExterna.NormalizarBaseUrl(baseUrl);
            var encabezadosAdicionales = new Dictionary<string, string> { { "accept", "text/plain" } };
            var request = ConstruccionLlamadaExterna.CrearRequestGetConBearer(
                baseNormalizada, $"sales/PaymentInstallments/{idContrato}", token, encabezadosAdicionales);
            var respuesta = await _clienteHttpExterno.EjecutarAsync(request, cancellationToken);

            if (respuesta.CodigoEstado == 404)
            {
                return null;
            }

            // Deserializar la respuesta con el wrapper
            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            if (respuesta.CodigoEstado < 200 || respuesta.CodigoEstado >= 300)
            {
                return null;
            }
            var respuestaWrapper = JsonSerializer.Deserialize<PagosInstalmentosAffinityRespuesta>(
                contenidoString,
                JsonOptions);

            // Validar que la respuesta sea exitosa
            if (respuestaWrapper == null || !respuestaWrapper.Status)
            {
                return null;
            }

            // Retornar los datos del campo data
            return respuestaWrapper.Data;
        }
        catch (JsonException ex)
        {
            _logger.Error("Error al deserializar respuesta de pagos desde Affinity", ex);
            return null;
        }
        catch (Exception ex)
        {
            _logger.Error("Error inesperado al consultar pagos desde Affinity", ex);
            return null;
        }
    }
}
