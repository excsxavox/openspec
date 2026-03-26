using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

/// <summary>
/// Manejador que llama vía gRPC a Conexión Externa (api/CustomerSupport/cancellation?client_id=...) y devuelve tipo + dato.
/// </summary>
public class CancelacionesCallCenterManejador : FichaClienteCallCenterManejadorBase
{
    private const string TipoCancelaciones = "cancelaciones";

    /// <summary>
    /// Inicializa el manejador con el cliente gRPC de Conexión Externa.
    /// </summary>
    public CancelacionesCallCenterManejador(IConexionExternaGrpcClient grpcClient)
        : base(TipoCancelaciones, grpcClient)
    {
    }

    /// <inheritdoc />
    protected override async Task<object?> ObtenerDatosAsync(
        string idAffinity,
        CancellationToken cancellationToken)
    {
        var respuesta = await GrpcClient.ObtenerCancelacionesCustomerSupportAsync(idAffinity, cancellationToken);
        var lista = respuesta?.Cancelaciones?.ToList() ?? new List<SaludSa.Compartido.Grpc.ConexionExterna.CancelacionCustomerSupportDto>();
        return new FichaClienteCallCenterDatosConLista(
            respuesta?.Exito ?? false,
            respuesta?.Mensaje ?? string.Empty,
            lista);
    }
}
