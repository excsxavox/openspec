using System.Text.Json;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

/// <summary>
/// Manejador que llama a CustomerSupport getAssistanceServicesByClientCompany con clientIdentification = idAffinity y devuelve tipo + dato (estructura status, data, error, message).
/// </summary>
public class ServicioClienteCallCenterManejador : IFichaClienteCallCenterManejador
{
    private const string TipoServicioCliente = "servicio-cliente";

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly IConexionExternaGrpcClient _grpcClient;

    /// <summary>
    /// Inicializa el manejador con el cliente gRPC de Conexión Externa
    /// </summary>
    public ServicioClienteCallCenterManejador(IConexionExternaGrpcClient grpcClient)
    {
        _grpcClient = grpcClient ?? throw new ArgumentNullException(nameof(grpcClient));
    }

    /// <inheritdoc />
    public async Task<FichaClienteCallCenterItem> ObtenerItemAsync(
        string idAffinity,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuesta = await _grpcClient.ObtenerServiciosAsistenciaPorClienteCompaniaAsync(
                idAffinity,
                idAffinity,
                cancellationToken);

            object? datos = null;
            if (respuesta?.Exito == true && !string.IsNullOrEmpty(respuesta.Contenido))
            {
                try
                {
                    datos = JsonSerializer.Deserialize<ServiciosAsistenciaClienteResponse>(respuesta.Contenido, JsonOptions);
                }
                catch (JsonException)
                {
                    datos = new { Exito = false, Mensaje = "Respuesta externa no es JSON válido", Contenido = respuesta.Contenido.Length > 500 ? respuesta.Contenido[..500] + "..." : respuesta.Contenido };
                }
            }
            else
            {
                datos = new { Exito = respuesta?.Exito ?? false, Mensaje = respuesta?.Mensaje ?? string.Empty };
            }

            return new FichaClienteCallCenterItem(TipoServicioCliente, datos);
        }
        catch (Exception ex)
        {
            return new FichaClienteCallCenterItem(
                TipoServicioCliente,
                new { Exito = false, Mensaje = ex.Message, Datos = (object?)null });
        }
    }
}
