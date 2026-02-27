using System.Text.Json;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

/// <summary>
/// Manejador que llama a CustomerSupport getAssistanceServicesByClientCompany y devuelve tipo "servicio-cliente" (estructura status, data, error, message).
/// </summary>
public class ServicioClienteCallCenterManejador : FichaClienteCallCenterManejadorBase
{
    private const string TipoServicioCliente = "servicio-cliente";
    private const int LongitudMaximaPreviewLog = 500;
    private const string ClaveLogJsonPreview = "JsonPreview";

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el manejador con el cliente gRPC de Conexión Externa y el logger.
    /// </summary>
    public ServicioClienteCallCenterManejador(
        IConexionExternaGrpcClient grpcClient,
        ILoggerPort loggerEventGrid)
        : base(TipoServicioCliente, grpcClient)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    protected override async Task<object?> ObtenerDatosAsync(
        string idAffinity,
        CancellationToken cancellationToken)
    {
        var respuesta = await GrpcClient.ObtenerServiciosAsistenciaPorClienteCompaniaAsync(
            idAffinity,
            idAffinity,
            cancellationToken);

        if (respuesta?.Exito == true && !string.IsNullOrEmpty(respuesta.Contenido))
        {
            try
            {
                var deserializado = JsonSerializer.Deserialize<ServiciosAsistenciaClienteResponse>(respuesta.Contenido, JsonOptions);
                if (deserializado != null)
                    return deserializado;
                return new FichaClienteCallCenterDatosConLista(false, "Respuesta externa vacía", null);
            }
            catch (JsonException ex)
            {
                var jsonPreview = respuesta.Contenido.Length > LongitudMaximaPreviewLog
                    ? string.Concat(respuesta.Contenido.AsSpan(0, LongitudMaximaPreviewLog), "...")
                    : respuesta.Contenido;
                _loggerEventGrid.Error(
                    "Error al deserializar respuesta de getAssistanceServicesByClientCompany",
                    ex,
                    new Dictionary<string, string> { { ClaveLogJsonPreview, jsonPreview } });
                return new FichaClienteCallCenterDatosConContenido(false, "Respuesta externa no es JSON válido", jsonPreview);
            }
        }

        return new FichaClienteCallCenterDatosConLista(respuesta?.Exito ?? false, respuesta?.Mensaje ?? string.Empty, null);
    }

    /// <inheritdoc />
    protected override object CrearDatosError(Exception ex) =>
        new FichaClienteCallCenterDatosConContenido(false, ex.Message, string.Empty);
}
