using System.Text.Json;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de servicios al cliente.
/// Cuando se proporcionan clientIdentification y assistanceCompanyId, consulta vía gRPC a Conexión Externa (CustomerSupport getAssistanceServicesByClientCompany).
/// </summary>
public class ServicioClienteRepositorio : IServicioClienteRepositorio
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IConexionExternaGrpcClient _conexionExternaGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con el cliente gRPC de Conexión Externa y el logger.
    /// </summary>
    /// <param name="conexionExternaGrpcClient">Cliente gRPC para Conexión Externa</param>
    /// <param name="loggerEventGrid">Logger para excepciones</param>
    public ServicioClienteRepositorio(
        IConexionExternaGrpcClient conexionExternaGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _conexionExternaGrpcClient = conexionExternaGrpcClient ?? throw new ArgumentNullException(nameof(conexionExternaGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene los servicios al cliente. Si se envían clientIdentification y assistanceCompanyId, consulta CustomerSupport vía gRPC y deserializa a la estructura (status, data, error, message).
    /// </summary>
    public async Task<ServiciosAsistenciaClienteResponse> ConsultarAsync(
        Guid? idCliente,
        string? clientIdentification,
        string? assistanceCompanyId,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(clientIdentification) && !string.IsNullOrWhiteSpace(assistanceCompanyId))
        {
            var respuesta = await _conexionExternaGrpcClient.ObtenerServiciosAsistenciaPorClienteCompaniaAsync(
                clientIdentification,
                assistanceCompanyId,
                cancellationToken);

            if (respuesta.Exito && !string.IsNullOrEmpty(respuesta.Contenido))
            {
                try
                {
                    var deserializado = JsonSerializer.Deserialize<ServiciosAsistenciaClienteResponse>(respuesta.Contenido, JsonOptions);
                    if (deserializado != null)
                        return deserializado;
                }
                catch (JsonException ex)
                {
                    _loggerEventGrid.Error("La respuesta del servicio externo no es un JSON válido.", ex);
                    throw new ErrorOperacionException("Error al interpretar la respuesta del servicio de asistencia.", ex);
                }
            }

            return RespuestaVacia();
        }

        // Sin parámetros de CustomerSupport: retornar estructura vacía (futuro: consulta por idCliente a BD u otro origen)
        return await Task.FromResult(RespuestaVacia());
    }

    private static ServiciosAsistenciaClienteResponse RespuestaVacia() => new()
    {
        Status = true,
        Data = new ServiciosAsistenciaData { Spouse = null, AssistancesList = new List<AssistancesListItem>() },
        Error = null,
        Message = "OK"
    };
}
