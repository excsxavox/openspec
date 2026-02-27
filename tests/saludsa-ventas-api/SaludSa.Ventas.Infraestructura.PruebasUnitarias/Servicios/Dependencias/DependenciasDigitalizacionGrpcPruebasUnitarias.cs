using Moq;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios.Dependencias;

/// <summary>
/// Pruebas unitarias para <see cref="DependenciasDigitalizacionGrpc"/>.
/// </summary>
public class DependenciasDigitalizacionGrpcPruebasUnitarias
{
    private static (IIntervinienteRepositorio, IClienteRepositorio, IDocumentoRepositorio, IServicioCatalogos) CrearMocks()
    {
        return (
            new Mock<IIntervinienteRepositorio>().Object,
            new Mock<IClienteRepositorio>().Object,
            new Mock<IDocumentoRepositorio>().Object,
            new Mock<IServicioCatalogos>().Object);
    }

    [Fact]
    public void Constructor_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var (_, clienteRepo, documentoRepo, servicioCatalogos) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasDigitalizacionGrpc(null!, clienteRepo, documentoRepo, servicioCatalogos));
        Assert.Equal("intervinienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var (intervinienteRepo, _, documentoRepo, servicioCatalogos) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasDigitalizacionGrpc(intervinienteRepo, null!, documentoRepo, servicioCatalogos));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConDocumentoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var (intervinienteRepo, clienteRepo, _, servicioCatalogos) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasDigitalizacionGrpc(intervinienteRepo, clienteRepo, null!, servicioCatalogos));
        Assert.Equal("documentoRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var (intervinienteRepo, clienteRepo, documentoRepo, _) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasDigitalizacionGrpc(intervinienteRepo, clienteRepo, documentoRepo, null!));
        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseYExponerPropiedades()
    {
        var (intervinienteRepo, clienteRepo, documentoRepo, servicioCatalogos) = CrearMocks();
        var dependencias = new DependenciasDigitalizacionGrpc(
            intervinienteRepo, clienteRepo, documentoRepo, servicioCatalogos);
        Assert.NotNull(dependencias);
        Assert.Same(intervinienteRepo, dependencias.IntervinienteRepositorio);
        Assert.Same(clienteRepo, dependencias.ClienteRepositorio);
        Assert.Same(documentoRepo, dependencias.DocumentoRepositorio);
        Assert.Same(servicioCatalogos, dependencias.ServicioCatalogos);
    }
}
