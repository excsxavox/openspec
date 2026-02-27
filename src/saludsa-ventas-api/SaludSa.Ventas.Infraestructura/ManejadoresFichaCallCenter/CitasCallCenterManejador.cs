using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

/// <summary>
/// Manejador que llama a CustomerSupport appointment con client_id = idAffinity y devuelve tipo + dato.
/// </summary>
public class CitasCallCenterManejador : IFichaClienteCallCenterManejador
{
    private const string TipoCitas = "citas";

    private readonly IConexionExternaGrpcClient _grpcClient;

    /// <summary>
    /// Inicializa el manejador con el cliente gRPC de Conexión Externa
    /// </summary>
    public CitasCallCenterManejador(IConexionExternaGrpcClient grpcClient)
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
            var respuesta = await _grpcClient.ObtenerCitasCustomerSupportAsync(idAffinity, cancellationToken);
            var datos = respuesta?.Citas?.ToList() ?? new List<SaludSa.Compartido.Grpc.ConexionExterna.CitaCustomerSupportDto>();
            return new FichaClienteCallCenterItem(
                TipoCitas,
                new { Exito = respuesta?.Exito ?? false, Mensaje = respuesta?.Mensaje ?? string.Empty, Datos = datos });
        }
        catch (Exception ex)
        {
            return new FichaClienteCallCenterItem(
                TipoCitas,
                new { Exito = false, Mensaje = ex.Message, Datos = (object?)null });
        }
    }
}
