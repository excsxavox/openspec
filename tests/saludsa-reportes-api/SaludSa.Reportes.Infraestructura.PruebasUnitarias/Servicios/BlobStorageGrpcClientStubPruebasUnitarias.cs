using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Grpc.Clientes;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="BlobStorageGrpcClientStub"/>.
/// </summary>
public class BlobStorageGrpcClientStubPruebasUnitarias
{
    private readonly BlobStorageGrpcClientStub _stub = new();

    [Fact]
    public async Task EliminarBlobAsync_SiempreRetornaFalse()
    {
        var resultado = await _stub.EliminarBlobAsync("c", "b", null, CancellationToken.None);
        Assert.False(resultado);
    }

    [Fact]
    public async Task ObtenerBlobAsync_SiempreRetornaNull()
    {
        var resultado = await _stub.ObtenerBlobAsync("c", "b", null, CancellationToken.None);
        Assert.Null(resultado);
    }

    [Fact]
    public async Task CrearBlobAsync_DeberiaLanzarNotSupportedException()
    {
        var ex = await Assert.ThrowsAsync<NotSupportedException>(() =>
            _stub.CrearBlobAsync("c", "b", Array.Empty<byte>(), cancellationToken: CancellationToken.None));

        Assert.Contains("Blob Storage no configurado", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CrearEstructuraCarpetasDigitalizacionAsync_DeberiaLanzarNotSupportedException()
    {
        var ex = await Assert.ThrowsAsync<NotSupportedException>(() =>
            _stub.CrearEstructuraCarpetasDigitalizacionAsync("raiz", cancellationToken: CancellationToken.None));

        Assert.Contains("estructura de carpetas", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Stub_ImplementaIBlobStorageGrpcClient()
    {
        Assert.IsAssignableFrom<IBlobStorageGrpcClient>(_stub);
    }
}
