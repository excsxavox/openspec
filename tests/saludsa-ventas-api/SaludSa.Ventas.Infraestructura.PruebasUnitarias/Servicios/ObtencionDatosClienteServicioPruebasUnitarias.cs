using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;
using Xunit;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ObtencionDatosClienteServicio"/>.
/// </summary>
public class ObtencionDatosClienteServicioPruebasUnitarias
{
    [Fact]
    public void Constructor_ConRepositoriosNull_DeberiaLanzarArgumentNullException()
    {
        var mockCatalogos = new Mock<ICatalogosGrpcClient>().Object;
        var mockLogger = new Mock<ILoggerPort>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosClienteServicio(null!, mockCatalogos, mockLogger));

        Assert.Equal("repositorios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCatalogosGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var dependencias = CrearDependenciasRepositoriosVenta();
        var mockLogger = new Mock<ILoggerPort>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosClienteServicio(dependencias, null!, mockLogger));

        Assert.Equal("catalogosGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var dependencias = CrearDependenciasRepositoriosVenta();
        var mockCatalogos = new Mock<ICatalogosGrpcClient>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosClienteServicio(dependencias, mockCatalogos, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerDatosClienteAsync_CuandoClienteNoExiste_DeberiaLanzarInvalidOperationException()
    {
        var idCliente = Guid.NewGuid();
        var dependencias = CrearDependenciasRepositoriosVenta();
        var mockClienteRepo = new Mock<IClienteRepositorio>();
        mockClienteRepo
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente?)null);
        dependencias = new DependenciasRepositoriosVenta(
            new Mock<IVentaRepositorio>().Object,
            mockClienteRepo.Object,
            new Mock<IIntervinienteRepositorio>().Object,
            new Mock<IDocumentoRepositorio>().Object,
            new Mock<IMetodoPagoClienteRepositorio>().Object,
            new Mock<IContactoRepositorio>().Object,
            new Mock<IInmuebleRepositorio>().Object);

        var servicio = new ObtencionDatosClienteServicio(
            dependencias,
            new Mock<ICatalogosGrpcClient>().Object,
            new Mock<ILoggerPort>().Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerDatosClienteAsync(idCliente, CancellationToken.None));

        Assert.Contains(idCliente.ToString(), ex.Message);
        Assert.Contains("cliente", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static DependenciasRepositoriosVenta CrearDependenciasRepositoriosVenta()
    {
        return new DependenciasRepositoriosVenta(
            new Mock<IVentaRepositorio>().Object,
            new Mock<IClienteRepositorio>().Object,
            new Mock<IIntervinienteRepositorio>().Object,
            new Mock<IDocumentoRepositorio>().Object,
            new Mock<IMetodoPagoClienteRepositorio>().Object,
            new Mock<IContactoRepositorio>().Object,
            new Mock<IInmuebleRepositorio>().Object);
    }
}
