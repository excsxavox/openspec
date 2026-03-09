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
/// Caso de uso que obtiene dependientes desde Affinity API
/// </summary>
public class ObtenerDependientesAffinityCasoDeUso : IObtenerDependientesAffinityCasoDeUso
{
    private readonly IClienteHttpExterno _clienteHttpExterno;
    private readonly IOptions<AffinityClienteOptions> _opcionesAffinity;
    private readonly IAffinityClientePort _affinityCliente;
    private readonly ILoggerPort _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Inicializa el caso de uso con las dependencias necesarias
    /// </summary>
    public ObtenerDependientesAffinityCasoDeUso(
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
    /// Ejecuta la obtención de dependientes desde Affinity API
    /// </summary>
    public async Task<List<DependienteAffinityDto>> EjecutarAsync(
        string numeroCertificado,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(numeroCertificado))
        {
            return new List<DependienteAffinityDto>();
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
                _logger.Error("Error al autenticar con Affinity para obtener dependientes", authEx);
                return new List<DependienteAffinityDto>();
            }

            var baseUrl = _opcionesAffinity.Value.BaseUrl;
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                throw new InvalidOperationException(
                    "AffinityClienteOptions.BaseUrl no está configurado. " +
                    "Debe venir de Key Vault: Affinity--BaseUrl");
            }

            var baseNormalizada = ConstruccionLlamadaExterna.NormalizarBaseUrl(baseUrl);
            var request = ConstruccionLlamadaExterna.CrearRequestGetConBearer(
                baseNormalizada, $"dependents/{numeroCertificado}", token);
            var respuesta = await _clienteHttpExterno.EjecutarAsync(request, cancellationToken);

            if (respuesta.CodigoEstado == 404)
            {
                return new List<DependienteAffinityDto>();
            }

            // Deserializar la respuesta con el wrapper
            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            if (respuesta.CodigoEstado < 200 || respuesta.CodigoEstado >= 300)
            {
                return new List<DependienteAffinityDto>();
            }
            var respuestaWrapper = JsonSerializer.Deserialize<DependientesAffinityRespuesta>(
                contenidoString,
                JsonOptions);

            // Validar que la respuesta sea exitosa
            if (respuestaWrapper == null || !respuestaWrapper.Status)
            {
                return new List<DependienteAffinityDto>();
            }

            // Retornar los dependientes del campo data
            return respuestaWrapper.Data ?? new List<DependienteAffinityDto>();
        }
        catch (JsonException ex)
        {
            _logger.Error("Error al deserializar respuesta de dependientes desde Affinity", ex);
            return new List<DependienteAffinityDto>();
        }
        catch (Exception ex)
        {
            _logger.Error("Error inesperado al consultar dependientes desde Affinity", ex);
            return new List<DependienteAffinityDto>();
        }
    }
}
