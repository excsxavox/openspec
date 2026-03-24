using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Crea la estructura virtual de carpetas de digitalización delegando en el servicio gRPC de Blob/Digitalización.
/// </summary>
public class ServicioCrearEstructuraVirtualBlobDigitalizacion : ICrearEstructuraVirtualBlobDigitalizacionServicio
{
    private readonly IBlobStorageGrpcClient _blobStorageGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el servicio.
    /// </summary>
    public ServicioCrearEstructuraVirtualBlobDigitalizacion(
        IBlobStorageGrpcClient blobStorageGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _blobStorageGrpcClient = blobStorageGrpcClient ?? throw new ArgumentNullException(nameof(blobStorageGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<CrearEstructuraVirtualBlobDigitalizacionSalida> CrearEstructuraAsync(
        string nombreCarpetaRaizSanitizado,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nombreCarpetaRaizSanitizado);

        try
        {
            var resultado = await _blobStorageGrpcClient.CrearEstructuraCarpetasDigitalizacionAsync(
                nombreCarpetaRaizSanitizado,
                contenedor: null,
                nombreConexion: null,
                cancellationToken);

            if (!resultado.Exito)
            {
                throw new ErrorOperacionException(
                    string.IsNullOrWhiteSpace(resultado.Mensaje)
                        ? "El servicio de digitalización no pudo crear la estructura de carpetas."
                        : resultado.Mensaje);
            }

            return new CrearEstructuraVirtualBlobDigitalizacionSalida(
                resultado.RutasMarcadoresCreadas,
                resultado.RutasMarcadoresExistentes);
        }
        catch (Exception ex)
        {
            if (ex is ErrorOperacionException)
            {
                throw;
            }

            _loggerEventGrid.Error(
                "Error al crear estructura de carpetas de digitalización vía gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { "NombreCarpetaRaiz", nombreCarpetaRaizSanitizado }
                });
            throw new ErrorOperacionException(
                "Error al crear la estructura de carpetas en el almacenamiento vía servicio de digitalización.",
                ex);
        }
    }
}
