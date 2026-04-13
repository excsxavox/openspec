using Grpc.Core;
using Reportes.Infraestructura.Servicios;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="VentasIncentivosReporteGrpcClientStub"/>.
/// </summary>
public class VentasIncentivosReporteGrpcClientStubPruebasUnitarias
{
    [Fact]
    public async Task ConsultarResumenIncentivosVentasMensualParaExportacionAsync_DeberiaLanzarNotSupportedException()
    {
        var stub = new VentasIncentivosReporteGrpcClientStub();

        var ex = await Assert.ThrowsAsync<NotSupportedException>(() =>
            stub.ConsultarResumenIncentivosVentasMensualParaExportacionAsync("{}", null, CancellationToken.None));

        Assert.Contains("gRPC", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
