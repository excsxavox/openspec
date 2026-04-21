using Microsoft.EntityFrameworkCore;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.DbContext;
using SaludSa.Ventas.Infraestructura.Repositorios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="ContactoRepositorio"/>.
/// </summary>
public class ContactoRepositorioPruebasUnitarias
{
    private static VentasDbContext CrearContextoInMemory()
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new VentasDbContext(options);
    }

    /// <summary>
    /// El constructor rechaza contexto nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConContextoNull_DeberiaLanzarArgumentNullException()
    {
        var logger = new Mock<ILoggerPort>().Object;
        var ex = Assert.Throws<ArgumentNullException>(() => new ContactoRepositorio(null!, logger));
        Assert.Equal("contexto", ex.ParamName);
    }

    /// <summary>
    /// El constructor rechaza logger nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        using var ctx = CrearContextoInMemory();
        var ex = Assert.Throws<ArgumentNullException>(() => new ContactoRepositorio(ctx, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    /// <summary>
    /// Sin contactos en base devuelve lista vacía y total 0.
    /// </summary>
    [Fact]
    public async Task ConsultarAsync_SinDatos_DeberiaRetornarVacio()
    {
        using var ctx = CrearContextoInMemory();
        var logger = new Mock<ILoggerPort>().Object;
        var repo = new ContactoRepositorio(ctx, logger);
        var idCliente = Guid.NewGuid();

        var (datos, total) = await repo.ConsultarAsync(
            idCliente,
            new ConsultarContactosFiltros(),
            pagina: 1,
            tamanoPagina: 10);

        Assert.Empty(datos);
        Assert.Equal(0, total);
    }
}
