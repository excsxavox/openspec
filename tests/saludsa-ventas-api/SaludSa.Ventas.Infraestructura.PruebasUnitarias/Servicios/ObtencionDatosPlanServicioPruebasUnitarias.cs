using Microsoft.EntityFrameworkCore;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.DbContext;
using SaludSa.Ventas.Infraestructura.Servicios;
using Xunit;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ObtencionDatosPlanServicio"/>.
/// </summary>
public class ObtencionDatosPlanServicioPruebasUnitarias
{
    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var logger = new Mock<ILoggerPort>().Object;
        var catalogos = new Mock<ICatalogosGrpcClient>().Object;
        var options = new DbContextOptionsBuilder<VentasDbContext>().UseInMemoryDatabase("test").Options;
        var factory = new Mock<IDbContextFactory<VentasDbContext>>();
        factory.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VentasDbContext(options));

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosPlanServicio(null!, logger, catalogos, factory.Object));

        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var servicioCatalogos = new Mock<IServicioCatalogos>().Object;
        var catalogos = new Mock<ICatalogosGrpcClient>().Object;
        var options = new DbContextOptionsBuilder<VentasDbContext>().UseInMemoryDatabase("test").Options;
        var factory = new Mock<IDbContextFactory<VentasDbContext>>();
        factory.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VentasDbContext(options));

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosPlanServicio(servicioCatalogos, null!, catalogos, factory.Object));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerNombrePlanAsync_ConIdEmpresaNull_DeberiaRetornarNull()
    {
        var servicioCatalogos = new Mock<IServicioCatalogos>().Object;
        var logger = new Mock<ILoggerPort>().Object;
        var catalogos = new Mock<ICatalogosGrpcClient>().Object;
        var options = new DbContextOptionsBuilder<VentasDbContext>().UseInMemoryDatabase("test").Options;
        var factory = new Mock<IDbContextFactory<VentasDbContext>>();
        factory.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VentasDbContext(options));

        var servicio = new ObtencionDatosPlanServicio(servicioCatalogos, logger, catalogos, factory.Object);

        var resultado = await servicio.ObtenerNombrePlanAsync(idPlan: 1, idEmpresa: null, CancellationToken.None);

        Assert.Null(resultado);
    }
}
