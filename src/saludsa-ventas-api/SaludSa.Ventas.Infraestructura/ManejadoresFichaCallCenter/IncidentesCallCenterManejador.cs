using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

/// <summary>
/// Manejador que llama a CustomerSupport incident (api/CustomerSupport/incident?client_id=...) y devuelve tipo + dato.
/// </summary>
public class IncidentesCallCenterManejador : FichaClienteCallCenterManejadorBase
{
    private const string TipoIncidentes = "incidentes";

    /// <summary>
    /// Inicializa el manejador con el cliente gRPC de Conexión Externa.
    /// </summary>
    public IncidentesCallCenterManejador(IConexionExternaGrpcClient grpcClient)
        : base(TipoIncidentes, grpcClient)
    {
    }

    /// <inheritdoc />
    protected override async Task<object?> ObtenerDatosAsync(
        string idAffinity,
        CancellationToken cancellationToken)
    {
        var respuesta = await GrpcClient.ObtenerIncidentesCustomerSupportAsync(idAffinity, cancellationToken);
        var lista = respuesta?.Incidentes?.ToList() ?? new List<SaludSa.Compartido.Grpc.ConexionExterna.IncidenteCustomerSupportDto>();
        return new FichaClienteCallCenterDatosConLista(
            respuesta?.Exito ?? false,
            respuesta?.Mensaje ?? string.Empty,
            lista);
    }
}
