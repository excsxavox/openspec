using System.Text.Json;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioCrearSolicitudAsistenciaCustomerSupport para crear una solicitud de asistencia
/// en CustomerSupport API (POST api/CustomerSupport/assistanceRequest) mediante la API de conexión externa usando gRPC.
/// </summary>
public class ServicioCrearSolicitudAsistenciaCustomerSupport : IServicioCrearSolicitudAsistenciaCustomerSupport
{
    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IConexionExternaGrpcClient _conexionExternaGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del servicio de creación de solicitud de asistencia.
    /// </summary>
    /// <param name="conexionExternaGrpcClient">Cliente gRPC de conexión externa.</param>
    /// <param name="loggerEventGrid">Logger para eventos y excepciones.</param>
    public ServicioCrearSolicitudAsistenciaCustomerSupport(
        IConexionExternaGrpcClient conexionExternaGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _conexionExternaGrpcClient = conexionExternaGrpcClient ?? throw new ArgumentNullException(nameof(conexionExternaGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Crea una solicitud de asistencia en CustomerSupport API mediante la API de conexión externa usando gRPC.
    /// </summary>
    public async Task<CrearSolicitudAsistenciaResponse?> CrearSolicitudAsistenciaAsync(
        int contractId,
        int requestTypeId,
        int userId,
        CancellationToken cancellationToken = default)
    {
        if (contractId <= 0 || requestTypeId <= 0 || userId <= 0)
        {
            return null;
        }

        try
        {
            var response = await _conexionExternaGrpcClient.CrearSolicitudAsistenciaCustomerSupportAsync(
                contractId,
                requestTypeId,
                userId,
                cancellationToken);

            if (!response.Exito || string.IsNullOrWhiteSpace(response.Contenido))
            {
                return null;
            }

            var resultado = JsonSerializer.Deserialize<CrearSolicitudAsistenciaResponse>(response.Contenido, OpcionesJson);
            return resultado;
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error(
                "Error al deserializar respuesta de crear solicitud de asistencia desde gRPC",
                ex);
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al crear solicitud de asistencia desde API de conexión externa vía gRPC",
                ex);
            return null;
        }
    }
}
