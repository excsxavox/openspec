using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

/// <summary>
/// Manejador que llama vía gRPC a Conexión Externa, la cual invoca al externo
/// GET {BaseUrl}/api/CustomerSupport/welcomeCampaign?client_id={idAffinity}.
/// Devuelve tipo "welcome-campaign" y el dato (Exito, Mensaje, Registros).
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

    /// <inheritdoc />
    protected override object CrearDatosError(Exception ex) =>
        new FichaClienteCallCenterDatosConContenido(false, ex.Message, string.Empty);
}
