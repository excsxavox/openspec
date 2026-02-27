using System.Text.Json;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities.JsonConverters;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene productos de requerimiento desde Affinity API
/// </summary>
public class ObtenerProductosRequerimientoAffinityCasoDeUso : IObtenerProductosRequerimientoAffinityCasoDeUso
{
    private const string CLAVE_LOG_ID_COMPANIA = "IdCompania";
    private const string CLAVE_LOG_IDENTIFICACION = "Identificacion";
    private const string CLAVE_LOG_MENSAJE = "Mensaje";
    private const string CLAVE_LOG_STATUS_CODE = "StatusCode";
    private const string CLAVE_LOG_STATUS = "Status";

    private readonly IClienteHttpExterno _clienteHttpExterno;
    private readonly IOptions<CustomerSupportClienteOptions> _opcionesCustomerSupport;
    private readonly IAffinityClientePort _affinityCliente;
    private readonly ILoggerPort _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new IntOrDoubleJsonConverter() }
        // No usar PropertyNamingPolicy porque la API usa nombres mixtos (snake_case y camelCase)
    };

    /// <summary>
    /// Inicializa el caso de uso con las dependencias necesarias
    /// </summary>
    public ObtenerProductosRequerimientoAffinityCasoDeUso(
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
    /// Ejecuta la obtención de productos de requerimiento desde Affinity API
    /// </summary>
    public async Task<ObtenerProductosRequerimientoResultado> EjecutarAsync(
        (string IdCompania, string Identificacion) parametros,
        CancellationToken cancellationToken = default)
    {
        var (idCompania, identificacion) = parametros;

        if (string.IsNullOrWhiteSpace(idCompania))
        {
            _logger.Warning(
                "Se intentó consultar productos de requerimiento con ID de compañía vacío",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_COMPANIA, "null o vacío" }
                });
            return new ObtenerProductosRequerimientoResultado
            {
                Exito = false,
                Mensaje = "El ID de compañía es requerido"
            };
        }

        if (string.IsNullOrWhiteSpace(identificacion))
        {
            _logger.Warning(
                "Se intentó consultar productos de requerimiento con identificación vacía",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_IDENTIFICACION, "null o vacío" }
                });
            return new ObtenerProductosRequerimientoResultado
            {
                Exito = false,
                Mensaje = "La identificación es requerida"
            };
        }

        try
        {
            _logger.Info(
                "Iniciando obtención de productos de requerimiento",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_COMPANIA, idCompania },
                    { CLAVE_LOG_IDENTIFICACION, identificacion }
                });

            // Obtener el token de Affinity antes de hacer la petición
            string token;
            try
            {
                token = await _affinityCliente.AutenticarAsync(cancellationToken);
            }
            catch (Exception authEx)
            {
                _logger.Error(
                    "Error al autenticar con Affinity para obtener productos de requerimiento",
                    authEx,
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_ID_COMPANIA, idCompania },
                        { CLAVE_LOG_IDENTIFICACION, identificacion },
                        { CLAVE_LOG_MENSAJE, authEx.Message }
                    });
                return CrearRespuestaExitoConProductosVacios();
            }

            // Construir la URL completa de CustomerSupport
            var baseUrl = _opcionesCustomerSupport.Value.BaseUrl;
            
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                var errorMsg = "CustomerSupportClienteOptions.BaseUrl no está configurado. Debe venir de Key Vault: CustomerSupport--BaseUrl";
                throw new InvalidOperationException(errorMsg);
            }

            var normalizedUrl = baseUrl.TrimEnd();
            if (!normalizedUrl.EndsWith('/'))
            {
                normalizedUrl += '/';
            }

            var urlCompleta = $"{normalizedUrl}api/CustomerSupport/requirement?company_id={Uri.EscapeDataString(idCompania)}&identification={Uri.EscapeDataString(identificacion)}";
            _logger.Info(
                "Llamando a Affinity CustomerSupport API",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_COMPANIA, idCompania },
                    { CLAVE_LOG_IDENTIFICACION, identificacion },
                    { "BaseUrl", baseUrl },
                    { "CompleteUrl", urlCompleta }
                });

            // Preparar encabezados con el token Bearer
            var encabezados = new Dictionary<string, string>
            {
                { "Authorization", $"Bearer {token}" }
            };

            // Ejecutar la llamada mediante el cliente HTTP externo
            var request = new LlamadaExternaRequest
            {
                Url = urlCompleta,
                Metodo = "GET",
                Encabezados = encabezados,
                TimeoutSegundos = 30
            };

            var respuesta = await _clienteHttpExterno.EjecutarAsync(request, cancellationToken);

            // Deserializar la respuesta con el wrapper
            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);
            var responsePreview = contenidoString.Length > 1000 ? string.Concat(contenidoString.AsSpan(0, 1000), "...") : contenidoString;

            _logger.Info(
                "Respuesta recibida de Affinity CustomerSupport API",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_COMPANIA, idCompania },
                    { CLAVE_LOG_IDENTIFICACION, identificacion },
                    { CLAVE_LOG_STATUS_CODE, respuesta.CodigoEstado.ToString() },
                    { "ResponsePreview", responsePreview }
                });

            // Validar código de estado
            if (respuesta.CodigoEstado == 404)
            {
                _logger.Info(
                    "No se encontraron productos de requerimiento para la compañía e identificación",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_ID_COMPANIA, idCompania },
                        { CLAVE_LOG_IDENTIFICACION, identificacion }
                    });
                return CrearRespuestaExitoConProductosVacios();
            }

            if (respuesta.CodigoEstado < 200 || respuesta.CodigoEstado >= 300)
            {
                _logger.Warning(
                    "Error al consultar productos de requerimiento desde Affinity",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_ID_COMPANIA, idCompania },
                        { CLAVE_LOG_IDENTIFICACION, identificacion },
                        { CLAVE_LOG_STATUS_CODE, respuesta.CodigoEstado.ToString() },
                        { CLAVE_LOG_MENSAJE, contenidoString }
                    });
                return CrearRespuestaExitoConProductosVacios();
            }

            var respuestaWrapper = JsonSerializer.Deserialize<ProductosRequerimientoAffinityRespuesta>(
                contenidoString,
                JsonOptions);

            // Validar que la respuesta sea exitosa
            if (respuestaWrapper == null)
            {
                _logger.Warning(
                    "Respuesta nula al consultar productos de requerimiento desde Affinity",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_ID_COMPANIA, idCompania },
                        { CLAVE_LOG_IDENTIFICACION, identificacion }
                    });
                return CrearRespuestaExitoConProductosVacios();
            }

            // Si status es false, loguear el error y retornar lista vacía
            if (!respuestaWrapper.Status)
            {
                var errorMessage = respuestaWrapper.Error?.Message ?? respuestaWrapper.Message ?? "Error desconocido";
                _logger.Warning(
                    "Affinity retornó status false al consultar productos de requerimiento",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_ID_COMPANIA, idCompania },
                        { CLAVE_LOG_IDENTIFICACION, identificacion },
                        { CLAVE_LOG_STATUS, respuestaWrapper.Status.ToString() },
                        { CLAVE_LOG_MENSAJE, errorMessage }
                    });
                return CrearRespuestaExitoConProductosVacios();
            }

            // Mapear a DTO de aplicación y retornar resultado listo para el handler (plan_name -> PlanName)
            var datos = respuestaWrapper.Data ?? new List<ProductoRequerimientoAffinityDto>();
            var productos = datos.Select(p => new ProductoRequerimientoItemDto
            {
                ProductId = p.ProductId,
                ProductName = p.ProductName ?? string.Empty,
                ProductGroupId = p.ProductGroupId,
                ProductGroupName = p.ProductGroupName ?? string.Empty,
                PlanId = p.PlanId,
                PlanName = p.PlanName ?? string.Empty,
                ClientId = p.ClientId,
                StartDate = p.StartDate ?? string.Empty,
                EndDate = p.EndDate ?? string.Empty,
                ContractId = p.ContractId,
                CertificateNumber = p.CertificateNumber ?? string.Empty,
                StateContractName = p.StateContractName ?? string.Empty
            }).ToList();
            return new ObtenerProductosRequerimientoResultado
            {
                Exito = true,
                Mensaje = "Productos obtenidos exitosamente",
                Productos = productos
            };
        }
        catch (JsonException ex)
        {
            _logger.Error(
                "Error al deserializar respuesta de productos de requerimiento desde Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_COMPANIA, idCompania },
                    { CLAVE_LOG_IDENTIFICACION, identificacion },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return CrearRespuestaExitoConProductosVacios();
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error inesperado al consultar productos de requerimiento desde Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_COMPANIA, idCompania },
                    { CLAVE_LOG_IDENTIFICACION, identificacion },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return CrearRespuestaExitoConProductosVacios();
        }
    }

    /// <summary>
    /// Crea un resultado exitoso con lista de productos vacía (para errores o sin datos).
    /// </summary>
    private static ObtenerProductosRequerimientoResultado CrearRespuestaExitoConProductosVacios()
    {
        return new ObtenerProductosRequerimientoResultado
        {
            Exito = true,
            Mensaje = "Productos obtenidos exitosamente"
        };
    }
}
