using Grpc.Core;
using SaludSa.Compartido.Grpc.BlobStorage;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Implementación del cliente gRPC para consumir el servicio de Digitalización (anteriormente Blob Storage)
/// Actúa como adaptador puro: traduce llamadas gRPC a métodos simples sin lógica de negocio
/// </summary>
public class BlobStorageGrpcClient : IBlobStorageGrpcClient
{
    private readonly BlobStorageGrpc.BlobStorageGrpcClient _cliente;
    private readonly ILoggerPort _loggerEventGrid;

    public BlobStorageGrpcClient(
        BlobStorageGrpc.BlobStorageGrpcClient cliente,
        ILoggerPort loggerEventGrid)
    {
        _cliente = cliente ?? throw new ArgumentNullException(nameof(cliente));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<string> CrearBlobAsync(
        string contenedor,
        string nombreBlob,
        byte[] contenido,
        string? tipoContenido = null,
        Dictionary<string, string>? metadatos = null,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new CrearBlobSolicitud
            {
                Contenedor = contenedor,
                NombreBlob = nombreBlob,
                Contenido = Google.Protobuf.ByteString.CopyFrom(contenido)
            };

            if (!string.IsNullOrWhiteSpace(tipoContenido))
            {
                solicitud.TipoContenido = tipoContenido;
            }

            if (metadatos != null && metadatos.Count > 0)
            {
                foreach (var kvp in metadatos)
                {
                    solicitud.Metadatos.Add(kvp.Key, kvp.Value);
                }
            }

            if (!string.IsNullOrWhiteSpace(nombreConexion))
            {
                solicitud.NombreConexion = nombreConexion;
            }

            var respuesta = await _cliente.CrearBlobAsync(solicitud, cancellationToken: cancellationToken);

            if (!respuesta.Exito)
            {
                throw new InvalidOperationException($"Error al crear blob: {respuesta.Mensaje}");
            }

            return respuesta.Blob?.Uri ?? throw new InvalidOperationException("La respuesta no contiene la URI del blob");
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al crear blob",
                ex,
                new Dictionary<string, string>
                {
                    { "Contenedor", contenedor },
                    { "NombreBlob", nombreBlob },
                    { "Status", ex.StatusCode.ToString() }
                });
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<bool> EliminarBlobAsync(
        string contenedor,
        string nombreBlob,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new EliminarBlobSolicitud
            {
                Contenedor = contenedor,
                NombreBlob = nombreBlob
            };

            if (!string.IsNullOrWhiteSpace(nombreConexion))
            {
                solicitud.NombreConexion = nombreConexion;
            }

            var respuesta = await _cliente.EliminarBlobAsync(solicitud, cancellationToken: cancellationToken);

            return respuesta.Exito;
        }
        catch (RpcException ex)
        {
            if (ex.StatusCode == StatusCode.NotFound)
            {
                return false;
            }

            _loggerEventGrid.Error(
                "Error gRPC al eliminar blob",
                ex,
                new Dictionary<string, string>
                {
                    { "Contenedor", contenedor },
                    { "NombreBlob", nombreBlob },
                    { "Status", ex.StatusCode.ToString() }
                });
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<byte[]?> ObtenerBlobAsync(
        string contenedor,
        string nombreBlob,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new ObtenerBlobSolicitud
            {
                Contenedor = contenedor,
                NombreBlob = nombreBlob
            };

            if (!string.IsNullOrWhiteSpace(nombreConexion))
            {
                solicitud.NombreConexion = nombreConexion;
            }

            var respuesta = await _cliente.ObtenerBlobAsync(solicitud, cancellationToken: cancellationToken);

            if (!respuesta.Exito)
            {
                return null;
            }

            return respuesta.Contenido.ToByteArray();
        }
        catch (RpcException ex)
        {
            if (ex.StatusCode == StatusCode.NotFound)
            {
                return null;
            }

            _loggerEventGrid.Error(
                "Error gRPC al obtener blob",
                ex,
                new Dictionary<string, string>
                {
                    { "Contenedor", contenedor },
                    { "NombreBlob", nombreBlob },
                    { "Status", ex.StatusCode.ToString() }
                });
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<CrearEstructuraCarpetasDigitalizacionResultadoGrpc> CrearEstructuraCarpetasDigitalizacionAsync(
        string nombreCarpetaRaiz,
        string? contenedor = null,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new CrearEstructuraCarpetasDigitalizacionSolicitud
            {
                NombreCarpetaRaiz = nombreCarpetaRaiz ?? string.Empty
            };

            if (!string.IsNullOrWhiteSpace(contenedor))
            {
                solicitud.Contenedor = contenedor;
            }

            if (!string.IsNullOrWhiteSpace(nombreConexion))
            {
                solicitud.NombreConexion = nombreConexion;
            }

            var respuesta = await _cliente.CrearEstructuraCarpetasDigitalizacionAsync(
                solicitud,
                cancellationToken: cancellationToken);

            return new CrearEstructuraCarpetasDigitalizacionResultadoGrpc(
                respuesta.Exito,
                respuesta.Mensaje ?? string.Empty,
                respuesta.NombreCarpetaRaizSanitizado ?? string.Empty,
                respuesta.RutasMarcadoresCreadas.ToList(),
                respuesta.RutasMarcadoresExistentes.ToList());
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al crear estructura de carpetas de digitalización",
                ex,
                new Dictionary<string, string>
                {
                    { "NombreCarpetaRaiz", nombreCarpetaRaiz },
                    { "Status", ex.StatusCode.ToString() }
                });
            throw;
        }
    }
}
