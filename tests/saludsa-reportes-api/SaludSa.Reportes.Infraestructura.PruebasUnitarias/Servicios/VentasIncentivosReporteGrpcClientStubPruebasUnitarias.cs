using Grpc.Core;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="VentasIncentivosReporteGrpcClientStub"/>.
/// </summary>
public class VentasIncentivosReporteGrpcClientStubPruebasUnitarias
{
    [Fact]
    public async Task ConsultarResumenInternacionalParaExportacionAsync_DeberiaLanzarNotSupportedException()
    {
        var stub = new VentasIncentivosReporteGrpcClientStub();
        var solicitud = new ConsultarResumenInternacionalExportacionSolicitud();

        var ex = await Assert.ThrowsAsync<NotSupportedException>(() =>
            stub.ConsultarResumenInternacionalParaExportacionAsync(solicitud, null, CancellationToken.None));

        Assert.Contains("gRPC", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
