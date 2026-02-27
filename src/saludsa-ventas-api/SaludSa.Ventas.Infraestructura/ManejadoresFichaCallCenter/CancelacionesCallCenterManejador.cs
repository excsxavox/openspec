using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

/// <summary>
/// Segundo eslabón de la cadena: llama vía gRPC a Conexión Externa, que a su vez invoca al externo
/// GET {BaseUrl}/api/CustomerSupport/cancellation?client_id={idAffinity} (ej. .../cancellation?client_id=125).
/// La llamada siempre se hace desde Conexión Externa al servicio externo, nunca directo desde Ventas.
/// </summary>
public class CancelacionesCallCenterManejador : IFichaClienteCallCenterManejador
{
    private const string TipoCancelaciones = "cancelaciones";

    private readonly IConexionExternaGrpcClient _grpcClient;

    /// <summary>
    /// Inicializa el manejador con el cliente gRPC de Conexión Externa
    /// </summary>
    public CancelacionesCallCenterManejador(IConexionExternaGrpcClient grpcClient)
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
            var respuesta = await _grpcClient.ObtenerCancelacionesCustomerSupportAsync(idAffinity, cancellationToken);
            var datos = respuesta?.Cancelaciones?.ToList() ?? new List<SaludSa.Compartido.Grpc.ConexionExterna.CancelacionCustomerSupportDto>();
            return new FichaClienteCallCenterItem(
                TipoCancelaciones,
                new { Exito = respuesta?.Exito ?? false, Mensaje = respuesta?.Mensaje ?? string.Empty, Datos = datos });
        }
        catch (Exception ex)
        {
            return new FichaClienteCallCenterItem(
                TipoCancelaciones,
                new { Exito = false, Mensaje = ex.Message, Datos = (object?)null });
        }
    }
}
