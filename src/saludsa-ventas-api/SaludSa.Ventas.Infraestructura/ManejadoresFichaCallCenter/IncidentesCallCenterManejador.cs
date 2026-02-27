using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

/// <summary>
/// Manejador que llama a CustomerSupport incident (api/CustomerSupport/incident?client_id=...) y devuelve tipo + dato.
/// </summary>
public class IncidentesCallCenterManejador : IFichaClienteCallCenterManejador
{
    private const string TipoIncidentes = "incidentes";

    private readonly IConexionExternaGrpcClient _grpcClient;

    /// <summary>
    /// Inicializa el manejador con el cliente gRPC de Conexión Externa
    /// </summary>
    public IncidentesCallCenterManejador(IConexionExternaGrpcClient grpcClient)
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
            var respuesta = await _grpcClient.ObtenerIncidentesCustomerSupportAsync(idAffinity, cancellationToken);
            var datos = respuesta?.Incidentes?.ToList() ?? new List<SaludSa.Compartido.Grpc.ConexionExterna.IncidenteCustomerSupportDto>();
            return new FichaClienteCallCenterItem(
                TipoIncidentes,
                new { Exito = respuesta?.Exito ?? false, Mensaje = respuesta?.Mensaje ?? string.Empty, Datos = datos });
        }
        catch (Exception ex)
        {
            return new FichaClienteCallCenterItem(
                TipoIncidentes,
                new
                {
                    Exito = false,
                    Mensaje = ex.Message ?? "Error inesperado al obtener incidentes",
                    Datos = new List<SaludSa.Compartido.Grpc.ConexionExterna.IncidenteCustomerSupportDto>()
                });
        }
    }
}
