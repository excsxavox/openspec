using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ObtencionDatosClienteServicio"/>.
/// </summary>
public class ObtencionDatosClienteServicioPruebasUnitarias
{
    private static DependenciasRepositoriosVenta CrearDependenciasRepositorios(
        IClienteRepositorio? clienteRepositorio = null,
        IIntervinienteRepositorio? intervinienteRepositorio = null)
    {
        var mockVenta = new Mock<IVentaRepositorio>();
        var mockCliente = clienteRepositorio ?? new Mock<IClienteRepositorio>().Object;
        var mockInterviniente = intervinienteRepositorio ?? new Mock<IIntervinienteRepositorio>().Object;
        var mockDocumento = new Mock<IDocumentoRepositorio>();
        var mockMetodoPago = new Mock<IMetodoPagoClienteRepositorio>();
        var mockContacto = new Mock<IContactoRepositorio>();
        var mockInmueble = new Mock<IInmuebleRepositorio>();

        return new DependenciasRepositoriosVenta(
            mockVenta.Object,
            mockCliente,
            mockInterviniente,
            mockDocumento.Object,
            mockMetodoPago.Object,
            mockContacto.Object,
            mockInmueble.Object);
    }

    [Fact]
    public void Constructor_ConRepositoriosNull_DeberiaLanzarArgumentNullException()
    {
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosClienteServicio(null!, mockCatalogos.Object, mockLogger.Object));

        Assert.Equal("repositorios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var dependencias = CrearDependenciasRepositorios();
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosClienteServicio(dependencias, null!, mockLogger.Object));

        Assert.Equal("catalogosGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var dependencias = CrearDependenciasRepositorios();
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosClienteServicio(dependencias, mockCatalogos.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerDatosClienteAsync_CuandoClienteNoExiste_DeberiaLanzarInvalidOperationException()
    {
        var idCliente = Guid.NewGuid();
        var mockClienteRepo = new Mock<IClienteRepositorio>();
        mockClienteRepo
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cliente?)null);

        var dependencias = CrearDependenciasRepositorios(clienteRepositorio: mockClienteRepo.Object);
        var servicio = new ObtencionDatosClienteServicio(
            dependencias,
            new Mock<ICatalogosGrpcClient>().Object,
            new Mock<ILoggerPort>().Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerDatosClienteAsync(idCliente, CancellationToken.None));

        Assert.Contains(idCliente.ToString(), ex.Message);
    }
}
