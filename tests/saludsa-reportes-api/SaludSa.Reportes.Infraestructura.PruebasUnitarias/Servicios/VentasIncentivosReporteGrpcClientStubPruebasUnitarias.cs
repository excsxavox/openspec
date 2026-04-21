using Grpc.Core;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Aplicacion.Contratos;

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
            stub.ConsultarResumenIncentivosVentasMensualParaExportacionAsync(
                "{}",
                new List<PerfilIncentivoExportacionEntrada>
                {
                    new()
                    {
                        IdPerfil = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6"),
                        CodigoPerfil = "VENDEDOR"
                    }
                },
                null,
                CancellationToken.None));

        Assert.Contains("gRPC", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ConsultarIncentivoMisVentasParaExportacionAsync_DeberiaLanzarNotSupportedException()
    {
        var stub = new VentasIncentivosReporteGrpcClientStub();

        var ex = await Assert.ThrowsAsync<NotSupportedException>(() =>
            stub.ConsultarIncentivoMisVentasParaExportacionAsync("{}", null, CancellationToken.None));

        Assert.Contains("gRPC", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ObtenerDatosExportacionIncentivosPorPuntosConsultaYTotalAsync_DeberiaLanzarNotSupportedException()
    {
        var stub = new VentasIncentivosReporteGrpcClientStub();

        var ex = await Assert.ThrowsAsync<NotSupportedException>(() =>
            stub.ObtenerDatosExportacionIncentivosPorPuntosConsultaYTotalAsync("{}", null, CancellationToken.None));

        Assert.Contains("gRPC", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ObtenerDatosExportacionIncentivosPorVentasConsultaYTotalAsync_DeberiaLanzarNotSupportedException()
    {
        var stub = new VentasIncentivosReporteGrpcClientStub();

        var ex = await Assert.ThrowsAsync<NotSupportedException>(() =>
            stub.ObtenerDatosExportacionIncentivosPorVentasConsultaYTotalAsync("{}", null, CancellationToken.None));

        Assert.Contains("gRPC", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
