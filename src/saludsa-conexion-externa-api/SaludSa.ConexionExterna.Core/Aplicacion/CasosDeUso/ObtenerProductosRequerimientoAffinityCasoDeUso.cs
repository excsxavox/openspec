using System.Text.Json;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene productos de requerimiento desde Affinity API
/// </summary>
public class ObtenerProductosRequerimientoAffinityCasoDeUso : IObtenerProductosRequerimientoAffinityCasoDeUso
{
    private readonly IClienteHttpExterno _clienteHttpExterno;
    private readonly IOptions<CustomerSupportClienteOptions> _opcionesCustomerSupport;
    private readonly IAffinityClientePort _affinityCliente;
    private readonly ILoggerPort _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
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
            return new ObtenerProductosRequerimientoResultado
            {
                Exito = false,
                Mensaje = "El ID de compañía es requerido"
            };
        }

        if (string.IsNullOrWhiteSpace(identificacion))
        {
            return new ObtenerProductosRequerimientoResultado
            {
                Exito = false,
                Mensaje = "La identificación es requerida"
            };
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
                _logger.Error("Error al autenticar con Affinity para obtener productos de requerimiento", authEx);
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

            var urlCompleta = $"{normalizedUrl}CustomerSupport/requirement?company_id={Uri.EscapeDataString(idCompania)}&identification={Uri.EscapeDataString(identificacion)}";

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

            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            // Validar código de estado
            if (respuesta.CodigoEstado == 404 || respuesta.CodigoEstado < 200 || respuesta.CodigoEstado >= 300)
            {
                return CrearRespuestaExitoConProductosVacios();
            }

            var respuestaWrapper = JsonSerializer.Deserialize<ProductosRequerimientoAffinityRespuesta>(
                contenidoString,
                JsonOptions);

            if (respuestaWrapper == null || !respuestaWrapper.Status)
            {
                return CrearRespuestaExitoConProductosVacios();
            }

            // Mapear a DTO de aplicación y retornar resultado listo para el handler
            var datos = respuestaWrapper.Data ?? new List<ProductoRequerimientoAffinityDto>();
            var productos = datos.Select(p => new ProductoRequerimientoItemDto
            {
                Plan = p.PlanName ?? p.ProductName ?? string.Empty,
                ClientId = (int)p.ClientId,
                StartDate = p.StartDate ?? string.Empty,
                EndDate = p.EndDate ?? string.Empty,
                ContractId = (int)p.ContractId,
                CertificateNumber = p.CertificateNumber ?? string.Empty,
                ProductId = (int)p.ProductId,
                ProductName = p.ProductName ?? string.Empty,
                ProductGroupId = (int)p.ProductGroupId,
                ProductGroupName = p.ProductGroupName ?? string.Empty,
                PlanId = (int)p.PlanId,
                PlanName = p.PlanName ?? string.Empty,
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
            _logger.Error("Error al deserializar respuesta de productos de requerimiento desde Affinity", ex);
            return CrearRespuestaExitoConProductosVacios();
        }
        catch (Exception ex)
        {
            _logger.Error("Error inesperado al consultar productos de requerimiento desde Affinity", ex);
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
