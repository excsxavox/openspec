using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

/// <summary>
/// Manejador que llama a CustomerSupport qualityControl con client_id = idAffinity y devuelve tipo + dato.
/// </summary>
public class ControlCalidadCallCenterManejador : FichaClienteCallCenterManejadorBase
{
    private const string TipoControlCalidad = "control-calidad";

    /// <summary>
    /// Inicializa el manejador con el cliente gRPC de Conexión Externa.
    /// </summary>
    public ControlCalidadCallCenterManejador(IConexionExternaGrpcClient grpcClient)
        : base(TipoControlCalidad, grpcClient)
    {
    }

    /// <inheritdoc />
    protected override async Task<object?> ObtenerDatosAsync(
        string idAffinity,
        CancellationToken cancellationToken)
    {
        var respuesta = await GrpcClient.ObtenerControlCalidadCustomerSupportAsync(idAffinity, cancellationToken);
        var lista = respuesta?.Registros?.ToList() ?? new List<SaludSa.Compartido.Grpc.ConexionExterna.ControlCalidadCustomerSupportDto>();
        return new FichaClienteCallCenterDatosConLista(
            respuesta?.Exito ?? false,
            respuesta?.Mensaje ?? string.Empty,
            lista);
    }
}
