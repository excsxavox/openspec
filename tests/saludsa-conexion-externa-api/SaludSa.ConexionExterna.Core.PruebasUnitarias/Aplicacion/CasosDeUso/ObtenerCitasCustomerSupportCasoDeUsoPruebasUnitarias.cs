using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;
using Xunit;

namespace SaludSa.ConexionExterna.Core.PruebasUnitarias.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerCitasCustomerSupportCasoDeUso"/>.
/// </summary>
public class ObtenerCitasCustomerSupportCasoDeUsoPruebasUnitarias
{
    private const string UrlBasePruebas = "https://api-customersupport.test/";

    [Fact]
    public void Constructor_ConClienteHttpExternoNull_DeberiaLanzarArgumentNullException()
    {
        var opciones = Options.Create(new CustomerSupportClienteOptions { BaseUrl = UrlBasePruebas });
        var affinity = new Mock<IAffinityClientePort>().Object;
        var logger = new Mock<ILoggerPort>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerCitasCustomerSupportCasoDeUso(null!, opciones, affinity, logger));

        Assert.Equal("clienteHttpExterno", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConOpcionesCustomerSupportNull_DeberiaLanzarArgumentNullException()
    {
        var cliente = new Mock<IClienteHttpExterno>().Object;
        var affinity = new Mock<IAffinityClientePort>().Object;
        var logger = new Mock<ILoggerPort>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerCitasCustomerSupportCasoDeUso(cliente, null!, affinity, logger));

        Assert.Equal("opcionesCustomerSupport", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConAffinityClienteNull_DeberiaLanzarArgumentNullException()
    {
        var cliente = new Mock<IClienteHttpExterno>().Object;
        var opciones = Options.Create(new CustomerSupportClienteOptions { BaseUrl = UrlBasePruebas });
        var logger = new Mock<ILoggerPort>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerCitasCustomerSupportCasoDeUso(cliente, opciones, null!, logger));

        Assert.Equal("affinityCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var cliente = new Mock<IClienteHttpExterno>().Object;
        var opciones = Options.Create(new CustomerSupportClienteOptions { BaseUrl = UrlBasePruebas });
        var affinity = new Mock<IAffinityClientePort>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerCitasCustomerSupportCasoDeUso(cliente, opciones, affinity, null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConOpcionesNull_DeberiaLanzarArgumentNullException()
    {
        var cliente = new Mock<IClienteHttpExterno>().Object;
        var affinity = new Mock<IAffinityClientePort>().Object;
        var logger = new Mock<ILoggerPort>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerCitasCustomerSupportCasoDeUso(cliente, null!, affinity, logger));

        Assert.Equal("opcionesCustomerSupport", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConClientIdVacio_DeberiaRetornarListaVacia()
    {
        var cliente = new Mock<IClienteHttpExterno>().Object;
        var opciones = Options.Create(new CustomerSupportClienteOptions { BaseUrl = UrlBasePruebas });
        var affinity = new Mock<IAffinityClientePort>().Object;
        var logger = new Mock<ILoggerPort>().Object;
        var casoDeUso = new ObtenerCitasCustomerSupportCasoDeUso(cliente, opciones, affinity, logger);

        var resultado = await casoDeUso.EjecutarAsync("", CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConBaseUrlVacio_DeberiaLanzarInvalidOperationException()
    {
        var cliente = new Mock<IClienteHttpExterno>().Object;
        var opciones = Options.Create(new CustomerSupportClienteOptions { BaseUrl = "" });
        var affinity = new Mock<IAffinityClientePort>().Object;
        var logger = new Mock<ILoggerPort>().Object;
        var casoDeUso = new ObtenerCitasCustomerSupportCasoDeUso(cliente, opciones, affinity, logger);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            casoDeUso.EjecutarAsync("client-1", CancellationToken.None));

        Assert.Contains("BaseUrl", ex.Message);
    }
}
