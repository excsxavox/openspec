using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

/// <summary>
/// Manejador que llama vía gRPC a Conexión Externa (api/CustomerSupport/complaint/{id}) y devuelve tipo "complaint".
/// </summary>
public class ComplaintCallCenterManejador : FichaClienteCallCenterManejadorBase
{
    private const string TipoComplaint = "complaint";

    /// <summary>
    /// Inicializa el manejador con el cliente gRPC de Conexión Externa.
    /// </summary>
    public ComplaintCallCenterManejador(IConexionExternaGrpcClient grpcClient)
        : base(TipoComplaint, grpcClient)
    {
    }

    /// <inheritdoc />
    protected override async Task<object?> ObtenerDatosAsync(
        string idAffinity,
        CancellationToken cancellationToken)
    {
        var respuesta = await GrpcClient.ObtenerComplaintCustomerSupportAsync(idAffinity, cancellationToken);
        return new FichaClienteCallCenterDatosConContenido(
            respuesta?.Exito ?? false,
            respuesta?.Mensaje ?? string.Empty,
            respuesta?.Contenido ?? string.Empty);
    }

    /// <inheritdoc />
    protected override object CrearDatosError(Exception ex) =>
        new FichaClienteCallCenterDatosConContenido(false, ex.Message, string.Empty);
}
