using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

/// <summary>
/// Manejador que llama vía gRPC a Conexión Externa, la cual invoca al externo
/// GET {BaseUrl}/api/CustomerSupport/welcomeCampaign?client_id={idAffinity}.
/// Devuelve tipo "welcome-campaign" y el dato (Exito, Mensaje, Registros).
/// </summary>
public class WelcomeCampaignCallCenterManejador : IFichaClienteCallCenterManejador
{
    private const string TipoWelcomeCampaign = "welcome-campaign";

    private readonly IConexionExternaGrpcClient _grpcClient;

    /// <summary>
    /// Inicializa el manejador con el cliente gRPC de Conexión Externa
    /// </summary>
    public WelcomeCampaignCallCenterManejador(IConexionExternaGrpcClient grpcClient)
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
            var respuesta = await _grpcClient.ObtenerWelcomeCampaignCustomerSupportAsync(idAffinity, cancellationToken);

            object datos = new
            {
                Exito = respuesta?.Exito ?? false,
                Mensaje = respuesta?.Mensaje ?? string.Empty,
                Registros = respuesta?.Registros?.ToList() ?? new List<SaludSa.Compartido.Grpc.ConexionExterna.WelcomeCampaignCustomerSupportDto>()
            };

            return new FichaClienteCallCenterItem(TipoWelcomeCampaign, datos);
        }
        catch (Exception ex)
        {
            return new FichaClienteCallCenterItem(
                TipoWelcomeCampaign,
                new { Exito = false, Mensaje = ex.Message, Registros = new List<SaludSa.Compartido.Grpc.ConexionExterna.WelcomeCampaignCustomerSupportDto>() });
        }
    }
}
