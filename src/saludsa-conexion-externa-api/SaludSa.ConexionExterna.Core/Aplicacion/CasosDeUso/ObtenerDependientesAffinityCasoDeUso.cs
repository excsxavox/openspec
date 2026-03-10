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
    private const string CLAVE_LOG_NUMERO_CERTIFICADO = "NumeroCertificado";
    private const string CLAVE_LOG_CONTRACT_ID = "ContractId";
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
            _logger.Warning(
                "Se intentó consultar dependientes con número de certificado vacío",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_NUMERO_CERTIFICADO, "null o vacío" }
                });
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
                _logger.Error(
                    "Error al autenticar con Affinity para obtener dependientes",
                    authEx,
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado },
                        { CLAVE_LOG_MENSAJE, authEx.Message }
                    });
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

            // Validar código de estado
            if (respuesta.CodigoEstado == 404)
            {
                _logger.Info(
                    "No se encontraron dependientes para el certificado",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado }
                    });
                return new List<DependienteAffinityDto>();
            }

            // Deserializar la respuesta con el wrapper
            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            if (respuesta.CodigoEstado < 200 || respuesta.CodigoEstado >= 300)
            {
                _logger.Warning(
                    "Error al consultar dependientes desde Affinity",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado },
                        { CLAVE_LOG_STATUS_CODE, respuesta.CodigoEstado.ToString() },
                        { CLAVE_LOG_MENSAJE, contenidoString }
                    });
                return new List<DependienteAffinityDto>();
            }
            var respuestaWrapper = JsonSerializer.Deserialize<DependientesAffinityRespuesta>(
                contenidoString,
                JsonOptions);

            // Validar que la respuesta sea exitosa
            if (respuestaWrapper == null)
            {
                _logger.Warning(
                    "Respuesta nula al consultar dependientes desde Affinity",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado }
                    });
                return new List<DependienteAffinityDto>();
            }

            // Si status es false, loguear el error y retornar lista vacía
            if (!respuestaWrapper.Status)
            {
                var errorMessage = respuestaWrapper.Error?.Message ?? respuestaWrapper.Message ?? "Error desconocido";
                _logger.Warning(
                    "Affinity retornó status false al consultar dependientes",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado },
                        { CLAVE_LOG_STATUS, respuestaWrapper.Status.ToString() },
                        { CLAVE_LOG_MENSAJE, errorMessage }
                    });
                return new List<DependienteAffinityDto>();
            }

            // Retornar los dependientes del campo data
            return respuestaWrapper.Data ?? new List<DependienteAffinityDto>();
        }
        catch (JsonException ex)
        {
            _logger.Error(
                "Error al deserializar respuesta de dependientes desde Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return new List<DependienteAffinityDto>();
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error inesperado al consultar dependientes desde Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return new List<DependienteAffinityDto>();
        }
    }

    /// <inheritdoc />
    public async Task<List<DependienteAffinityDto>> EjecutarPorContratoAsync(
        int contractId,
        CancellationToken cancellationToken = default)
    {
        if (contractId <= 0)
        {
            _logger.Warning(
                "Se intentó consultar dependientes con contract_id inválido",
                new Dictionary<string, string> { { CLAVE_LOG_CONTRACT_ID, contractId.ToString() } });
            return new List<DependienteAffinityDto>();
        }

        try
        {
            var token = await _affinityCliente.AutenticarAsync(cancellationToken);

            var baseUrl = _opcionesAffinity.Value.BaseUrl;
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                throw new InvalidOperationException(
                    "AffinityClienteOptions.BaseUrl no está configurado. Debe venir de Key Vault: Affinity--BaseUrl");
            }

            var baseNormalizada = ConstruccionLlamadaExterna.NormalizarBaseUrl(baseUrl);
            var urlCompleta = baseNormalizada + "dependents/" + contractId;
            var request = ConstruccionLlamadaExterna.CrearRequestGetConBearer(
                baseNormalizada, $"dependents/{contractId}", token);
            var respuesta = await _clienteHttpExterno.EjecutarAsync(request, cancellationToken);

            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido ?? Array.Empty<byte>());
            const int maxConsoleLength = 4000;
            var bodyParaConsole = contenidoString.Length > maxConsoleLength
                ? contenidoString[..maxConsoleLength] + "... [truncado]"
                : contenidoString;
            Console.WriteLine($"[Affinity dependients] contractId={contractId} Url={urlCompleta} StatusCode={respuesta.CodigoEstado} Response={bodyParaConsole}");
            _logger.Info(
                "Affinity dependientes por contrato: respuesta recibida",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CONTRACT_ID, contractId.ToString() },
                    { "Url", urlCompleta },
                    { CLAVE_LOG_STATUS_CODE, respuesta.CodigoEstado.ToString() },
                    { "ContentLength", contenidoString.Length.ToString() }
                });

            if (respuesta.CodigoEstado == 404)
            {
                _logger.Info(
                    "No se encontraron dependientes para el contrato",
                    new Dictionary<string, string> { { CLAVE_LOG_CONTRACT_ID, contractId.ToString() } });
                return new List<DependienteAffinityDto>();
            }

            if (respuesta.CodigoEstado < 200 || respuesta.CodigoEstado >= 300)
            {
                _logger.Warning(
                    "Error al consultar dependientes desde Affinity por contrato",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CONTRACT_ID, contractId.ToString() },
                        { CLAVE_LOG_STATUS_CODE, respuesta.CodigoEstado.ToString() },
                        { CLAVE_LOG_MENSAJE, contenidoString.Length > 500 ? contenidoString[..500] + "..." : contenidoString }
                    });
                return new List<DependienteAffinityDto>();
            }

            var respuestaWrapper = JsonSerializer.Deserialize<DependientesAffinityRespuesta>(
                contenidoString, JsonOptions);
            if (respuestaWrapper == null || !respuestaWrapper.Status)
            {
                var errorMessage = respuestaWrapper?.Error?.Message ?? respuestaWrapper?.Message ?? "Error desconocido";
                _logger.Warning(
                    "Affinity retornó status false al consultar dependientes por contrato",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CONTRACT_ID, contractId.ToString() },
                        { CLAVE_LOG_MENSAJE, errorMessage }
                    });
                return new List<DependienteAffinityDto>();
            }

            var lista = respuestaWrapper.Data ?? new List<DependienteAffinityDto>();
            _logger.Info(
                "Affinity dependientes por contrato: deserializado correctamente",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CONTRACT_ID, contractId.ToString() },
                    { "Count", lista.Count.ToString() }
                });
            return lista;
        }
        catch (JsonException ex)
        {
            _logger.Error(
                "Error al deserializar respuesta de dependientes por contrato desde Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CONTRACT_ID, contractId.ToString() },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return new List<DependienteAffinityDto>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Affinity dependients] contractId={contractId} Exception: {ex.GetType().Name} Message={ex.Message}");
            _logger.Error(
                "Error inesperado al consultar dependientes por contrato desde Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CONTRACT_ID, contractId.ToString() },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return new List<DependienteAffinityDto>();
        }
    }

    /// <inheritdoc />
    public async Task<List<DependienteAffinityDto>> EjecutarPorClienteAsync(
        int clientIdAffinity,
        CancellationToken cancellationToken = default)
    {
        if (clientIdAffinity <= 0)
        {
            _logger.Warning(
                "Se intentó consultar dependientes con client_id inválido",
                new Dictionary<string, string> { { CLAVE_LOG_CLIENT_ID, clientIdAffinity.ToString() } });
            return new List<DependienteAffinityDto>();
        }

        try
        {
            var token = await _affinityCliente.AutenticarAsync(cancellationToken);

            var baseUrl = _opcionesAffinity.Value.BaseUrl;
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                throw new InvalidOperationException(
                    "AffinityClienteOptions.BaseUrl no está configurado. Debe venir de Key Vault: Affinity--BaseUrl");
            }

            // Misma ruta que certificado y contrato: GET dependents/{client_id} (BaseUrl ya incluye /api)
            var baseNormalizada = ConstruccionLlamadaExterna.NormalizarBaseUrl(baseUrl);
            var request = ConstruccionLlamadaExterna.CrearRequestGetConBearer(
                baseNormalizada, $"dependents/{clientIdAffinity}", token);
            var respuesta = await _clienteHttpExterno.EjecutarAsync(request, cancellationToken);

            if (respuesta.CodigoEstado == 404)
            {
                _logger.Info(
                    "No se encontraron dependientes para el cliente",
                    new Dictionary<string, string> { { CLAVE_LOG_CLIENT_ID, clientIdAffinity.ToString() } });
                return new List<DependienteAffinityDto>();
            }

            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);
            if (respuesta.CodigoEstado < 200 || respuesta.CodigoEstado >= 300)
            {
                _logger.Warning(
                    "Error al consultar dependientes desde Affinity por cliente",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientIdAffinity.ToString() },
                        { CLAVE_LOG_STATUS_CODE, respuesta.CodigoEstado.ToString() },
                        { CLAVE_LOG_MENSAJE, contenidoString }
                    });
                return new List<DependienteAffinityDto>();
            }

            var respuestaWrapper = JsonSerializer.Deserialize<DependientesAffinityRespuesta>(
                contenidoString, JsonOptions);
            if (respuestaWrapper == null || !respuestaWrapper.Status)
            {
                var errorMessage = respuestaWrapper?.Error?.Message ?? respuestaWrapper?.Message ?? "Error desconocido";
                _logger.Warning(
                    "Affinity retornó status false al consultar dependientes por cliente",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, clientIdAffinity.ToString() },
                        { CLAVE_LOG_MENSAJE, errorMessage }
                    });
                return new List<DependienteAffinityDto>();
            }

            return respuestaWrapper.Data ?? new List<DependienteAffinityDto>();
        }
        catch (JsonException ex)
        {
            _logger.Error(
                "Error al deserializar respuesta de dependientes por cliente desde Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, clientIdAffinity.ToString() },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return new List<DependienteAffinityDto>();
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error inesperado al consultar dependientes por cliente desde Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, clientIdAffinity.ToString() },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return new List<DependienteAffinityDto>();
        }
    }
}
