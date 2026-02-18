using System.Text.Json;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dtos;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioDependientes para consultar dependientes desde Affinity API
/// mediante la API de conexión externa
/// </summary>
public class ServicioDependientes : IServicioDependientes
{
    private const string CLAVE_LOG_NUMERO_CERTIFICADO = "NumeroCertificado";
    private const string CLAVE_LOG_MENSAJE = "Mensaje";
    private const string CLAVE_LOG_STATUS_CODE = "StatusCode";
    private const string CLAVE_LOG_STATUS = "Status";
    
    private readonly IServicioConexionExterna _servicioConexionExterna;
    private readonly IOptions<AffinityClienteOptions> _opcionesAffinity;
    private readonly IAffinityClientePort _affinityCliente;
    private readonly ILoggerPort _loggerEventGrid;
    
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Inicializa una nueva instancia del servicio de dependientes
    /// </summary>
    public ServicioDependientes(
        IServicioConexionExterna servicioConexionExterna,
        IOptions<AffinityClienteOptions> opcionesAffinity,
        IAffinityClientePort affinityCliente,
        ILoggerPort loggerEventGrid)
    {
        _servicioConexionExterna = servicioConexionExterna ?? throw new ArgumentNullException(nameof(servicioConexionExterna));
        _opcionesAffinity = opcionesAffinity ?? throw new ArgumentNullException(nameof(opcionesAffinity));
        _affinityCliente = affinityCliente ?? throw new ArgumentNullException(nameof(affinityCliente));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene los dependientes de un contrato desde Affinity API
    /// </summary>
    public async Task<List<DependienteExternoDto>> ObtenerDependientesAsync(
        string numeroCertificado,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(numeroCertificado))
        {
            _loggerEventGrid.Warning(
                "Se intentó consultar dependientes con número de certificado vacío",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_NUMERO_CERTIFICADO, "null o vacío" }
                });
            return new List<DependienteExternoDto>();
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
                _loggerEventGrid.Error(
                    "Error al autenticar con Affinity para obtener dependientes",
                    authEx,
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado },
                        { CLAVE_LOG_MENSAJE, authEx.Message }
                    });
                return new List<DependienteExternoDto>();
            }

            // Construir la URL completa de Affinity
            var baseUrl = _opcionesAffinity.Value.BaseUrl;
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                throw new InvalidOperationException(
                    "AffinityClienteOptions.BaseUrl no está configurado. " +
                    "Debe venir de Key Vault: Affinity--BaseUrl");
            }

            var normalizedUrl = baseUrl.TrimEnd();
            if (!normalizedUrl.EndsWith('/'))
            {
                normalizedUrl += '/';
            }

            var urlCompleta = $"{normalizedUrl}api/dependents/{numeroCertificado}";

            // Preparar encabezados con el token Bearer
            var encabezados = new Dictionary<string, string>
            {
                { "Authorization", $"Bearer {token}" }
            };

            // Ejecutar la llamada mediante la API de conexión externa
            var respuesta = await _servicioConexionExterna.EjecutarGetAsync(
                urlCompleta,
                encabezados,
                30,
                cancellationToken);

            // Validar código de estado
            if (respuesta.CodigoEstado == 404)
            {
                _loggerEventGrid.Info(
                    "No se encontraron dependientes para el certificado",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado }
                    });
                return new List<DependienteExternoDto>();
            }

            if (respuesta.CodigoEstado < 200 || respuesta.CodigoEstado >= 300)
            {
                _loggerEventGrid.Warning(
                    "Error al consultar dependientes desde Affinity mediante conexión externa",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado },
                        { CLAVE_LOG_STATUS_CODE, respuesta.CodigoEstado.ToString() },
                        { CLAVE_LOG_MENSAJE, respuesta.Contenido }
                    });
                return new List<DependienteExternoDto>();
            }

            // Deserializar la respuesta con el wrapper
            var respuestaWrapper = JsonSerializer.Deserialize<DependientesApiResponse>(
                respuesta.Contenido,
                JsonOptions);

            // Validar que la respuesta sea exitosa
            if (respuestaWrapper == null)
            {
                _loggerEventGrid.Warning(
                    "Respuesta nula al consultar dependientes desde Affinity",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado }
                    });
                return new List<DependienteExternoDto>();
            }

            // Si status es false, loguear el error y retornar lista vacía
            if (!respuestaWrapper.Status)
            {
                var errorMessage = respuestaWrapper.Error?.Message ?? respuestaWrapper.Message ?? "Error desconocido";
                _loggerEventGrid.Warning(
                    "Affinity retornó status false al consultar dependientes",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado },
                        { CLAVE_LOG_STATUS, respuestaWrapper.Status.ToString() },
                        { CLAVE_LOG_MENSAJE, errorMessage }
                    });
                return new List<DependienteExternoDto>();
            }

            // Retornar los dependientes del campo data
            return respuestaWrapper.Data ?? new List<DependienteExternoDto>();
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error(
                "Error al deserializar respuesta de dependientes desde Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return new List<DependienteExternoDto>();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al consultar dependientes desde Affinity mediante conexión externa",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return new List<DependienteExternoDto>();
        }
    }
}

/// <summary>
/// DTO que representa la respuesta completa de la API de dependientes
/// </summary>
internal record DependientesApiResponse
{
    /// <summary>
    /// Indica si la operación fue exitosa
    /// </summary>
    public bool Status { get; init; }

    /// <summary>
    /// Lista de dependientes
    /// </summary>
    public List<DependienteExternoDto>? Data { get; init; }

    /// <summary>
    /// Información de error si existe
    /// </summary>
    public ErrorInfoDto? Error { get; init; }

    /// <summary>
    /// Mensaje de la respuesta
    /// </summary>
    public string? Message { get; init; }
}
