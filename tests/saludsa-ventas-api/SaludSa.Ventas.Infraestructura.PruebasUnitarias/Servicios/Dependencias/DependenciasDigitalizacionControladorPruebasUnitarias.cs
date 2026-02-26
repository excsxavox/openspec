using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios.Dependencias;

/// <summary>
/// Pruebas unitarias para <see cref="DependenciasDigitalizacionControlador"/>.
/// </summary>
public class DependenciasDigitalizacionControladorPruebasUnitarias
{
    private static (IIntervinienteRepositorio, IClienteRepositorio, IDocumentoRepositorio, IServicioCatalogos, IConversionCodigosAffinityServicio) CrearMocks()
    {
        return (
            new Mock<IIntervinienteRepositorio>().Object,
            new Mock<IClienteRepositorio>().Object,
            new Mock<IDocumentoRepositorio>().Object,
            new Mock<IServicioCatalogos>().Object,
            new Mock<IConversionCodigosAffinityServicio>().Object);
    }

    [Fact]
    public void Constructor_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var (_, clienteRepo, documentoRepo, servicioCatalogos, conversionServicio) = CrearMocks();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasDigitalizacionControlador(
                null!,
                clienteRepo,
                documentoRepo,
                servicioCatalogos,
                conversionServicio));

        Assert.Equal("intervinienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var (intervinienteRepo, _, documentoRepo, servicioCatalogos, conversionServicio) = CrearMocks();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasDigitalizacionControlador(
                intervinienteRepo,
                null!,
                documentoRepo,
                servicioCatalogos,
                conversionServicio));

        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConDocumentoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var (intervinienteRepo, clienteRepo, _, servicioCatalogos, conversionServicio) = CrearMocks();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasDigitalizacionControlador(
                intervinienteRepo,
                clienteRepo,
                null!,
                servicioCatalogos,
                conversionServicio));

        Assert.Equal("documentoRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var (intervinienteRepo, clienteRepo, documentoRepo, _, conversionServicio) = CrearMocks();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasDigitalizacionControlador(
                intervinienteRepo,
                clienteRepo,
                documentoRepo,
                null!,
                conversionServicio));

        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConversionCodigosAffinityServicioNull_DeberiaLanzarArgumentNullException()
    {
        var (intervinienteRepo, clienteRepo, documentoRepo, servicioCatalogos, _) = CrearMocks();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasDigitalizacionControlador(
                intervinienteRepo,
                clienteRepo,
                documentoRepo,
                servicioCatalogos,
                null!));

        Assert.Equal("conversionCodigosAffinityServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseYExponerPropiedades()
    {
        var (intervinienteRepo, clienteRepo, documentoRepo, servicioCatalogos, conversionServicio) = CrearMocks();

        var dependencias = new DependenciasDigitalizacionControlador(
            intervinienteRepo,
            clienteRepo,
            documentoRepo,
            servicioCatalogos,
            conversionServicio);

        Assert.NotNull(dependencias);
        Assert.Same(intervinienteRepo, dependencias.IntervinienteRepositorio);
        Assert.Same(clienteRepo, dependencias.ClienteRepositorio);
        Assert.Same(documentoRepo, dependencias.DocumentoRepositorio);
        Assert.Same(servicioCatalogos, dependencias.ServicioCatalogos);
        Assert.Same(conversionServicio, dependencias.ConversionCodigosAffinityServicio);
    }
}
