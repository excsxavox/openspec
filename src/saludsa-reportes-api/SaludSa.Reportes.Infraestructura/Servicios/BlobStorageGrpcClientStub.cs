using SaludSa.Compartido.Grpc.Clientes;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Stub del cliente gRPC de Blob Storage cuando no está configurada la URL.
/// Permite que la API de Reportes arranque; las exportaciones no obtendrán imágenes desde Blob Storage por gRPC.
/// </summary>
public class BlobStorageGrpcClientStub : IBlobStorageGrpcClient
{
    /// <inheritdoc />
    public Task<string> CrearBlobAsync(
        string contenedor,
        string nombreBlob,
        byte[] contenido,
        string? tipoContenido = null,
        Dictionary<string, string>? metadatos = null,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Cliente gRPC Blob Storage no configurado (gRPC:BlobStorageUrl). No se puede crear blob.");
    }

    /// <inheritdoc />
    public Task<bool> EliminarBlobAsync(
        string contenedor,
        string nombreBlob,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(false);
    }

    /// <inheritdoc />
    public Task<byte[]?> ObtenerBlobAsync(
        string contenedor,
        string nombreBlob,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<byte[]?>(null);
    }

    /// <inheritdoc />
    public Task<CrearEstructuraCarpetasDigitalizacionResultadoGrpc> CrearEstructuraCarpetasDigitalizacionAsync(
        string nombreCarpetaRaiz,
        string? contenedor = null,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException(
            "Cliente gRPC Blob Storage no configurado (gRPC:BlobStorageUrl). No se puede crear estructura de carpetas de digitalización.");
    }

    /// <inheritdoc />
    public Task<MoverBlobDigitalizacionResultadoGrpc> MoverBlobDigitalizacionAsync(
        string nombreCarpetaRaiz,
        string carpetaOrigen,
        string carpetaDestino,
        string rutaRelativaBlob,
        string? contenedor = null,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException(
            "Cliente gRPC Blob Storage no configurado (gRPC:BlobStorageUrl). No se puede mover blob de digitalización.");
    }
}
