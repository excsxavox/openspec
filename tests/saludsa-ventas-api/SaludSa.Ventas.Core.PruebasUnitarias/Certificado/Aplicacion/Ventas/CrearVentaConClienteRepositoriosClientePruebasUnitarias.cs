using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas;

/// <summary>
/// Pruebas del agregador de repositorios para crear venta con cliente.
/// </summary>
public class CrearVentaConClienteRepositoriosClientePruebasUnitarias
{
    [Fact]
    public void Constructor_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearVentaConClienteRepositoriosCliente(
                null!,
                new Mock<IClienteRepositorio>().Object,
                new Mock<IContactoRepositorio>().Object));
        Assert.Equal("intervinienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearVentaConClienteRepositoriosCliente(
                new Mock<IIntervinienteRepositorio>().Object,
                null!,
                new Mock<IContactoRepositorio>().Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConContactoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearVentaConClienteRepositoriosCliente(
                new Mock<IIntervinienteRepositorio>().Object,
                new Mock<IClienteRepositorio>().Object,
                null!));
        Assert.Equal("contactoRepositorio", ex.ParamName);
    }
}
