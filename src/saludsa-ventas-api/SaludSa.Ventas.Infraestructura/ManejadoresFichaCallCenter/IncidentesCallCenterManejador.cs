using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Infraestructura.Servicios;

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
        try
        {
            var respuesta = await GrpcClient.ObtenerIncidentesCustomerSupportAsync(idAffinity, cancellationToken);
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
                    Datos = new List<IncidenteExternoDto>()
                });
        }
    }
}
