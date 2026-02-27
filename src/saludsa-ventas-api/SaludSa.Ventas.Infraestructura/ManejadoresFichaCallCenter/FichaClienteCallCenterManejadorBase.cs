using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

/// <summary>
/// Clase base genérica para manejadores de Ficha Cliente Call Center.
/// Centraliza el patrón try/catch y la construcción del ítem (tipo + datos); las derivadas solo implementan la obtención de datos.
/// </summary>
public abstract class FichaClienteCallCenterManejadorBase : IFichaClienteCallCenterManejador
{
    private readonly string _tipo;

    /// <summary>
    /// Cliente gRPC de Conexión Externa para llamar a las APIs CustomerSupport.
    /// </summary>
    protected IConexionExternaGrpcClient GrpcClient { get; }

    /// <summary>
    /// Inicializa la base con el identificador del tipo de ítem y el cliente gRPC.
    /// </summary>
    /// <param name="tipo">Identificador del ítem en la respuesta (ej. "incidentes", "cancelaciones", "servicio-cliente").</param>
    /// <param name="grpcClient">Cliente gRPC de Conexión Externa.</param>
    protected FichaClienteCallCenterManejadorBase(string tipo, IConexionExternaGrpcClient grpcClient)
    {
        _tipo = tipo ?? throw new ArgumentNullException(nameof(tipo));
        GrpcClient = grpcClient ?? throw new ArgumentNullException(nameof(grpcClient));
    }

    /// <inheritdoc />
    public async Task<FichaClienteCallCenterItem> ObtenerItemAsync(
        string idAffinity,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var datos = await ObtenerDatosAsync(idAffinity, cancellationToken);
            return new FichaClienteCallCenterItem(_tipo, datos);
        }
        catch (Exception ex)
        {
            var datosError = CrearDatosError(ex);
            return new FichaClienteCallCenterItem(_tipo, datosError);
        }
    }

    /// <summary>
    /// Obtiene los datos del servicio externo para este manejador. Las derivadas implementan la llamada gRPC y el mapeo.
    /// </summary>
    /// <param name="idAffinity">ID del cliente en Affinity (client_id).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Objeto con los datos a devolver en el ítem (puede ser anónimo o DTO).</returns>
    protected abstract Task<object?> ObtenerDatosAsync(
        string idAffinity,
        CancellationToken cancellationToken);

    /// <summary>
    /// Crea el objeto de datos cuando ocurre una excepción. Las derivadas pueden sobreescribir para usar otra estructura (ej. Contenido en lugar de Datos).
    /// </summary>
    /// <param name="ex">Excepción capturada.</param>
    /// <returns>Estructura definida en contrato (Exito = false, Mensaje de error).</returns>
    protected virtual object CrearDatosError(Exception ex) =>
        new FichaClienteCallCenterDatosConLista(false, ex.Message, null);
}
