using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

/// <summary>
/// Manejador que llama a CustomerSupport qualityControl con client_id = idAffinity y devuelve tipo + dato.
/// </summary>
public class ControlCalidadCallCenterManejador : IFichaClienteCallCenterManejador
{
    private const string TipoControlCalidad = "control-calidad";

    private readonly IConexionExternaGrpcClient _grpcClient;

    /// <summary>
    /// Inicializa el manejador con el cliente gRPC de Conexión Externa
    /// </summary>
    public ControlCalidadCallCenterManejador(IConexionExternaGrpcClient grpcClient)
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
            var respuesta = await _grpcClient.ObtenerControlCalidadCustomerSupportAsync(idAffinity, cancellationToken);
            var datos = respuesta?.Registros?.ToList() ?? new List<SaludSa.Compartido.Grpc.ConexionExterna.ControlCalidadCustomerSupportDto>();
            return new FichaClienteCallCenterItem(
                TipoControlCalidad,
                new { Exito = respuesta?.Exito ?? false, Mensaje = respuesta?.Mensaje ?? string.Empty, Datos = datos });
        }
        catch (Exception ex)
        {
            return new FichaClienteCallCenterItem(
                TipoControlCalidad,
                new { Exito = false, Mensaje = ex.Message, Datos = (object?)null });
        }
    }
}
