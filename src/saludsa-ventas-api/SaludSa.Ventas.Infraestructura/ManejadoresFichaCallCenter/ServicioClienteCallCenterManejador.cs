using System.Text.Json;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

/// <summary>
/// Manejador que llama a CustomerSupport getAssistanceServicesByClientCompany y devuelve tipo "servicio-cliente" (estructura status, data, error, message).
/// </summary>
public class ServicioClienteCallCenterManejador : FichaClienteCallCenterManejadorBase
{
    private const string TipoServicioCliente = "servicio-cliente";

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    /// <summary>
    /// Inicializa el manejador con el cliente gRPC de Conexión Externa.
    /// </summary>
    public ServicioClienteCallCenterManejador(IConexionExternaGrpcClient grpcClient)
        : base(TipoServicioCliente, grpcClient)
    {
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
            catch (JsonException)
            {
                var contenidoTruncado = respuesta.Contenido.Length > 500 ? respuesta.Contenido[..500] + "..." : respuesta.Contenido;
                return new FichaClienteCallCenterDatosConContenido(false, "Respuesta externa no es JSON válido", contenidoTruncado);
            }
        }

        return new FichaClienteCallCenterDatosConLista(respuesta?.Exito ?? false, respuesta?.Mensaje ?? string.Empty, null);
    }
}
