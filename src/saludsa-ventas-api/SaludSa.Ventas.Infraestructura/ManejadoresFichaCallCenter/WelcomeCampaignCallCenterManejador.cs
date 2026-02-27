using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

/// <summary>
/// Manejador que llama vía gRPC a Conexión Externa (api/CustomerSupport/welcomeCampaign?client_id=...) y devuelve tipo "welcome-campaign".
/// </summary>
public class WelcomeCampaignCallCenterManejador : FichaClienteCallCenterManejadorBase
{
    private const string TipoWelcomeCampaign = "welcome-campaign";

    /// <summary>
    /// Inicializa el manejador con el cliente gRPC de Conexión Externa.
    /// </summary>
    public WelcomeCampaignCallCenterManejador(IConexionExternaGrpcClient grpcClient)
        : base(TipoWelcomeCampaign, grpcClient)
    {
    }

    /// <inheritdoc />
    protected override async Task<object?> ObtenerDatosAsync(
        string idAffinity,
        CancellationToken cancellationToken)
    {
        var respuesta = await GrpcClient.ObtenerWelcomeCampaignCustomerSupportAsync(idAffinity, cancellationToken);
        return new FichaClienteCallCenterDatosConContenido(
            respuesta?.Exito ?? false,
            respuesta?.Mensaje ?? string.Empty,
            respuesta?.Contenido ?? string.Empty);
    }

    /// <inheritdoc />
    protected override object CrearDatosError(Exception ex) =>
        new FichaClienteCallCenterDatosConContenido(false, ex.Message, string.Empty);
}
