using System.Text.Json;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioServiciosAsistenciaPorClienteCompania para consultar servicios de asistencia por cliente y compañía
/// desde CustomerSupport API (getAssistanceServicesByClientCompany) mediante la API de conexión externa usando gRPC.
/// </summary>
public class ServicioServiciosAsistenciaPorClienteCompania : IServicioServiciosAsistenciaPorClienteCompania
{
    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IConexionExternaGrpcClient _conexionExternaGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del servicio de servicios de asistencia por cliente y compañía.
    /// </summary>
    /// <param name="conexionExternaGrpcClient">Cliente gRPC de conexión externa.</param>
    /// <param name="loggerEventGrid">Logger para eventos y excepciones.</param>
    public ServicioServiciosAsistenciaPorClienteCompania(
        IConexionExternaGrpcClient conexionExternaGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _conexionExternaGrpcClient = conexionExternaGrpcClient ?? throw new ArgumentNullException(nameof(conexionExternaGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene los servicios de asistencia por cliente y compañía desde CustomerSupport API mediante la API de conexión externa usando gRPC.
    /// </summary>
    public async Task<ServiciosAsistenciaClienteResponse?> ObtenerServiciosAsistenciaAsync(
        string identificacionCliente,
        string idCompaniaAsistencia,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(identificacionCliente) || string.IsNullOrWhiteSpace(idCompaniaAsistencia))
        {
            return null;
        }

        try
        {
            var response = await _conexionExternaGrpcClient.ObtenerServiciosAsistenciaPorClienteCompaniaAsync(
                identificacionCliente,
                idCompaniaAsistencia,
                cancellationToken);

            if (!response.Exito || string.IsNullOrWhiteSpace(response.Contenido))
            {
                return null;
            }

            var resultado = JsonSerializer.Deserialize<ServiciosAsistenciaClienteResponse>(response.Contenido, OpcionesJson);
            return resultado;
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error(
                "Error al deserializar respuesta de servicios de asistencia por cliente y compañía desde gRPC",
                ex);
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al consultar servicios de asistencia por cliente y compañía desde API de conexión externa vía gRPC",
                ex);
            return null;
        }
    }
}
