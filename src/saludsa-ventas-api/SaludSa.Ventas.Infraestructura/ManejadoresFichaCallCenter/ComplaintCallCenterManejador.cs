using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

/// <summary>
/// Manejador que llama vía gRPC a Conexión Externa, la cual invoca al externo
/// GET {BaseUrl}/api/CustomerSupport/complaint/{idAffinity}.
/// Devuelve tipo "complaint" y el dato (Exito, Mensaje, Contenido).
/// </summary>
public class ComplaintCallCenterManejador : IFichaClienteCallCenterManejador
{
    private const string TipoComplaint = "complaint";

    private readonly IConexionExternaGrpcClient _grpcClient;

    /// <summary>
    /// Inicializa el manejador con el cliente gRPC de Conexión Externa
    /// </summary>
    public ComplaintCallCenterManejador(IConexionExternaGrpcClient grpcClient)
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
            var respuesta = await _grpcClient.ObtenerComplaintCustomerSupportAsync(idAffinity, cancellationToken);

            object datos = new
            {
                Exito = respuesta?.Exito ?? false,
                Mensaje = respuesta?.Mensaje ?? string.Empty,
                Contenido = respuesta?.Contenido ?? string.Empty
            };

            return new FichaClienteCallCenterItem(TipoComplaint, datos);
        }
        catch (Exception ex)
        {
            return new FichaClienteCallCenterItem(
                TipoComplaint,
                new { Exito = false, Mensaje = ex.Message, Contenido = string.Empty });
        }
    }
}
