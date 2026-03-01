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
        var listaVacia = new List<SaludSa.Compartido.Grpc.ConexionExterna.ControlCalidadCustomerSupportDto>();
        try
        {
            var respuesta = await _grpcClient.ObtenerControlCalidadCustomerSupportAsync(idAffinity, cancellationToken);
            var datos = respuesta?.Registros?.ToList() ?? listaVacia;
            return new FichaClienteCallCenterItem(
                TipoControlCalidad,
                new
                {
                    Exito = respuesta?.Exito ?? false,
                    Mensaje = respuesta?.Mensaje ?? "Control de calidad obtenido exitosamente",
                    Datos = datos
                });
        }
        catch (Exception ex)
        {
            return new FichaClienteCallCenterItem(
                TipoControlCalidad,
                new
                {
                    Exito = false,
                    Mensaje = ex.Message ?? "Error inesperado al obtener control de calidad",
                    Datos = listaVacia
                });
        }
    }
}
