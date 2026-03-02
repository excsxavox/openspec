using Moq;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Infraestructura.Repositorios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="CancelacionesClienteRepositorio"/>.
/// </summary>
public class CancelacionesClienteRepositorioPruebasUnitarias
{
    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var mockGrpc = new Mock<SaludSa.Compartido.Grpc.Clientes.IConexionExternaGrpcClient>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CancelacionesClienteRepositorio(null!, mockGrpc.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConexionExternaGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var mockCliente = new Mock<IClienteRepositorio>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CancelacionesClienteRepositorio(mockCliente.Object, null!));
        Assert.Equal("conexionExternaGrpcClient", ex.ParamName);
    }

    [Fact]
    public async Task ConsultarPorIdClienteAsync_ClienteNoEncontrado_DeberiaRetornarListaVacia()
    {
        var mockCliente = new Mock<IClienteRepositorio>();
        var mockGrpc = new Mock<SaludSa.Compartido.Grpc.Clientes.IConexionExternaGrpcClient>();
        mockCliente
            .Setup(x => x.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cliente?)null);

        var repo = new CancelacionesClienteRepositorio(mockCliente.Object, mockGrpc.Object);
        var resultado = await repo.ConsultarPorIdClienteAsync(Guid.NewGuid());

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        mockGrpc.Verify(
            x => x.ObtenerCancelacionesCustomerSupportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ConsultarPorIdClienteAsync_ClienteSinIdAffinity_DeberiaRetornarListaVacia()
    {
        var idCliente = Guid.NewGuid();
        var cliente = new Cliente(idCliente, new Cliente.ClienteConfiguracion { IdAffinity = null }, "test");
        var mockCliente = new Mock<IClienteRepositorio>();
        var mockGrpc = new Mock<SaludSa.Compartido.Grpc.Clientes.IConexionExternaGrpcClient>();
        mockCliente
            .Setup(x => x.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        var repo = new CancelacionesClienteRepositorio(mockCliente.Object, mockGrpc.Object);
        var resultado = await repo.ConsultarPorIdClienteAsync(idCliente);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        mockGrpc.Verify(
            x => x.ObtenerCancelacionesCustomerSupportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ConsultarPorIdClienteAsync_ClienteConIdAffinityYRespuestaConCancelaciones_DeberiaMapearYRetornarLista()
    {
        var idCliente = Guid.NewGuid();
        var cliente = new Cliente(idCliente, new Cliente.ClienteConfiguracion { IdAffinity = 100 }, "test");
        var mockCliente = new Mock<IClienteRepositorio>();
        var mockGrpc = new Mock<SaludSa.Compartido.Grpc.Clientes.IConexionExternaGrpcClient>();
        mockCliente
            .Setup(x => x.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        var cancelacionDto = new CancelacionCustomerSupportDto { Title = "Poliza X", EventDate = "2024-01-15", Reason = "Motivo" };
        var response = new ObtenerCancelacionesCustomerSupportResponse { Exito = true };
        response.Cancelaciones.Add(cancelacionDto);

        mockGrpc
            .Setup(x => x.ObtenerCancelacionesCustomerSupportAsync("100", It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var repo = new CancelacionesClienteRepositorio(mockCliente.Object, mockGrpc.Object);
        var resultado = await repo.ConsultarPorIdClienteAsync(idCliente);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal(idCliente, resultado[0].IdCliente);
        Assert.Equal("Poliza X", resultado[0].NumeroPoliza);
        Assert.Equal("Motivo", resultado[0].Motivo);
    }
}
