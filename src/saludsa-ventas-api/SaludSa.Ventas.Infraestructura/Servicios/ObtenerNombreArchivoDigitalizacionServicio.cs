using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación de <see cref="IObtenerNombreArchivoDigitalizacionServicio"/> que usa el cliente gRPC de Conexión Externa.
/// </summary>
public class ObtenerNombreArchivoDigitalizacionServicio : IObtenerNombreArchivoDigitalizacionServicio
{
    private readonly IConexionExternaGrpcClient _conexionExternaGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el servicio con el cliente gRPC de Conexión Externa.
    /// </summary>
    /// <param name="conexionExternaGrpcClient">Cliente gRPC para Conexión Externa.</param>
    /// <param name="loggerEventGrid">Logger para Event Grid (errores).</param>
    public ObtenerNombreArchivoDigitalizacionServicio(
        IConexionExternaGrpcClient conexionExternaGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _conexionExternaGrpcClient = conexionExternaGrpcClient ?? throw new ArgumentNullException(nameof(conexionExternaGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<string?> ObtenerNombreArchivoAsync(
        int contractId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuesta = await _conexionExternaGrpcClient.ObtenerNombreArchivoDigitalizacionAsync(
                contractId,
                cancellationToken);

            if (respuesta.Exito && !string.IsNullOrWhiteSpace(respuesta.NombreArchivo))
            {
                return respuesta.NombreArchivo;
            }

            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener nombre de archivo de digitalizacion desde Conexion Externa", ex);
            return null;
        }
    }
}
