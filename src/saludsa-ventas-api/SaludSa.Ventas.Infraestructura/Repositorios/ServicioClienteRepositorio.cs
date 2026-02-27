using System.Text.Json;
using SaludSa.Compartido.Grpc.Clientes;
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

    /// <summary>
    /// Inicializa el repositorio con el cliente gRPC de Conexión Externa
    /// </summary>
    /// <param name="conexionExternaGrpcClient">Cliente gRPC para Conexión Externa</param>
    public ServicioClienteRepositorio(IConexionExternaGrpcClient conexionExternaGrpcClient)
    {
        _conexionExternaGrpcClient = conexionExternaGrpcClient ?? throw new ArgumentNullException(nameof(conexionExternaGrpcClient));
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
                catch (JsonException)
                {
                    // Si el externo no devuelve JSON válido, devolver estructura con status false y mensaje
                    return new ServiciosAsistenciaClienteResponse
                    {
                        Status = false,
                        Data = null,
                        Error = new ServiciosAsistenciaError
                        {
                            Code = -1,
                            Title = "Error de formato",
                            Message = "La respuesta del servicio externo no es un JSON válido.",
                            DebugMessage = respuesta.Contenido.Length > 500 ? respuesta.Contenido[..500] + "..." : respuesta.Contenido
                        },
                        Message = "Error al interpretar la respuesta del servicio de asistencia."
                    };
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
