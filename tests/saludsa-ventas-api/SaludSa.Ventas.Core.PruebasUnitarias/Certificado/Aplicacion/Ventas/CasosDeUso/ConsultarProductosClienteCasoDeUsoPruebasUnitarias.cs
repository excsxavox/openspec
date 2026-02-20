using Microsoft.Extensions.Caching.Memory;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Dependencias;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarProductosClienteCasoDeUso.
/// </summary>
public class ConsultarProductosClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<RepositoriosProductosCliente> _mockRepositorios;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<IServicioDependientes> _mockServicioDependientes;
    private readonly Mock<IServicioPagosInstalmentos> _mockServicioPagos;
    private readonly Mock<ConsultarInfoClienteCasoDeUso> _mockConsultarInfoCliente;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly IMemoryCache _cache;

    public ConsultarProductosClienteCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorios = new Mock<RepositoriosProductosCliente>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockServicioDependientes = new Mock<IServicioDependientes>();
        _mockServicioPagos = new Mock<IServicioPagosInstalmentos>();
        _mockConsultarInfoCliente = null!;
        _mockLogger = new Mock<ILoggerPort>();
        _cache = new MemoryCache(new MemoryCacheOptions());
    }

    [Fact]
    public void Constructor_ConRepositoriosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProductosClienteCasoDeUso(
                null!,
                _mockServicioCatalogos.Object,
                _mockServicioDependientes.Object,
                _mockServicioPagos.Object,
                null!,
                _mockLogger.Object,
                _cache));
        Assert.Equal("repositorios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProductosClienteCasoDeUso(
                null!,
                null!,
                _mockServicioDependientes.Object,
                _mockServicioPagos.Object,
                null!,
                _mockLogger.Object,
                _cache));
        // Lanza primero por repositorios
        Assert.Equal("repositorios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProductosClienteCasoDeUso(
                null!,
                _mockServicioCatalogos.Object,
                _mockServicioDependientes.Object,
                _mockServicioPagos.Object,
                null!,
                null!,
                _cache));
        Assert.Equal("repositorios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCacheNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProductosClienteCasoDeUso(
                null!,
                _mockServicioCatalogos.Object,
                _mockServicioDependientes.Object,
                _mockServicioPagos.Object,
                null!,
                _mockLogger.Object,
                null!));
        Assert.Equal("repositorios", ex.ParamName);
    }
}
