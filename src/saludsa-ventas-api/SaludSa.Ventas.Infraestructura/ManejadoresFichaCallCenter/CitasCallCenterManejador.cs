using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

/// <summary>
/// Manejador que llama a CustomerSupport appointment con client_id = idAffinity y devuelve tipo + dato.
/// </summary>
public class CitasCallCenterManejador : FichaClienteCallCenterManejadorBase
{
    private const string TipoCitas = "citas";

    /// <summary>
    /// Inicializa el manejador con el cliente gRPC de Conexión Externa.
    /// </summary>
    public CitasCallCenterManejador(IConexionExternaGrpcClient grpcClient)
        : base(TipoCitas, grpcClient)
    {
    }

    /// <inheritdoc />
    protected override async Task<object?> ObtenerDatosAsync(
        string idAffinity,
        CancellationToken cancellationToken)
    {
        var respuesta = await GrpcClient.ObtenerCitasCustomerSupportAsync(idAffinity, cancellationToken);
        var lista = respuesta?.Citas?.ToList() ?? new List<SaludSa.Compartido.Grpc.ConexionExterna.CitaCustomerSupportDto>();
        return new FichaClienteCallCenterDatosConLista(
            respuesta?.Exito ?? false,
            respuesta?.Mensaje ?? string.Empty,
            lista);
    }
}
