using Reportes.Infraestructura.Servicios;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="BlobStorageGrpcClientStub"/>.
/// Verifica el comportamiento del stub cuando el cliente gRPC no está configurado.
/// </summary>
public class BlobStorageGrpcClientStubPruebasUnitarias
{
    private readonly BlobStorageGrpcClientStub _stub;

    public BlobStorageGrpcClientStubPruebasUnitarias()
    {
        _stub = new BlobStorageGrpcClientStub();
    }

    [Fact]
    public void Constructor_DeberiaInstanciarseCorrectamente()
    {
        Assert.NotNull(_stub);
    }

    [Fact]
    public async Task CrearBlobAsync_DeberiaLanzarNotSupportedException()
    {
        var ex = await Assert.ThrowsAsync<NotSupportedException>(() =>
            _stub.CrearBlobAsync("contenedor", "blob.txt", Array.Empty<byte>()));

        Assert.Contains("Cliente gRPC Blob Storage no configurado", ex.Message);
        Assert.Contains("No se puede crear blob", ex.Message);
    }

    [Fact]
    public async Task EliminarBlobAsync_DeberiaRetornarFalse()
    {
        var resultado = await _stub.EliminarBlobAsync("contenedor", "blob.txt");

        Assert.False(resultado);
    }

    [Fact]
    public async Task ObtenerBlobAsync_DeberiaRetornarNull()
    {
        var resultado = await _stub.ObtenerBlobAsync("contenedor", "blob.txt");

        Assert.Null(resultado);
    }
}
