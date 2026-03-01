using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

/// <summary>
/// Manejador que llama a CustomerSupport customerService (api/CustomerSupport/customerService?client_id=...) y devuelve tipo "servicio-cliente" con Exito, Mensaje, Datos.
/// </summary>
public class ServicioClienteCallCenterManejador : FichaClienteCallCenterManejadorBase
{
    private const string TipoServicioCliente = "servicio-cliente";
    private const int LongitudMaximaPreviewLog = 500;
    private const string ClaveLogJsonPreview = "JsonPreview";

    private readonly IConexionExternaGrpcClient _grpcClient;

    /// <summary>
    /// Inicializa el manejador con el cliente gRPC de Conexión Externa y el logger.
    /// </summary>
    public ServicioClienteCallCenterManejador(
        IConexionExternaGrpcClient grpcClient,
        ILoggerPort loggerEventGrid)
        : base(TipoServicioCliente, grpcClient)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    protected override async Task<object?> ObtenerDatosAsync(
        string idAffinity,
        CancellationToken cancellationToken)
    {
        var listaVacia = new List<SaludSa.Compartido.Grpc.ConexionExterna.CustomerServiceCustomerSupportDto>();
        try
        {
            var respuesta = await _grpcClient.ObtenerCustomerServiceCustomerSupportAsync(idAffinity, cancellationToken);
            var datos = respuesta?.Registros?.ToList() ?? listaVacia;
            return new FichaClienteCallCenterItem(
                TipoServicioCliente,
                new
                {
                    Exito = respuesta?.Exito ?? false,
                    Mensaje = respuesta?.Mensaje ?? "Servicio al cliente obtenido exitosamente",
                    Datos = datos
                });
        }
        catch (Exception ex)
        {
            return new FichaClienteCallCenterItem(
                TipoServicioCliente,
                new
                {
                    Exito = false,
                    Mensaje = ex.Message ?? "Error inesperado al obtener servicio al cliente",
                    Datos = listaVacia
                });
        }

        return new FichaClienteCallCenterDatosConLista(respuesta?.Exito ?? false, respuesta?.Mensaje ?? string.Empty, null);
    }

    /// <inheritdoc />
    protected override object CrearDatosError(Exception ex) =>
        new FichaClienteCallCenterDatosConContenido(false, ex.Message, string.Empty);
}
