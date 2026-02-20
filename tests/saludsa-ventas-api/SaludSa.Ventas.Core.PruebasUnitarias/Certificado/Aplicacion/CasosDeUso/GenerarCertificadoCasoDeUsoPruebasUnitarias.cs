using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para GenerarCertificadoCasoDeUso.
/// Caso de uso complejo con servicios externos (Affinity API, catálogos, imágenes).
/// </summary>
public class GenerarCertificadoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioAffinityApi> _mockServicioAffinity;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<ICatalogoCertificadosServicio> _mockCatalogoCertificados;
    private readonly Mock<IServicioImagenes> _mockServicioImagenes;
    private readonly Mock<ILoggerPort> _mockLogger;

    public GenerarCertificadoCasoDeUsoPruebasUnitarias()
    {
        _mockServicioAffinity = new Mock<IServicioAffinityApi>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockCatalogoCertificados = new Mock<ICatalogoCertificadosServicio>();
        _mockServicioImagenes = new Mock<IServicioImagenes>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    [Fact]
    public void Constructor_ConCatalogoCertificadosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new GenerarCertificadoCasoDeUso(
                _mockServicioAffinity.Object, _mockServicioCatalogos.Object, null!,
                _mockServicioImagenes.Object, _mockLogger.Object));
        Assert.Equal("catalogoCertificadosServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new GenerarCertificadoCasoDeUso(
                _mockServicioAffinity.Object, _mockServicioCatalogos.Object,
                _mockCatalogoCertificados.Object, _mockServicioImagenes.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_SinPlantillas_DeberiaRetornarFallo()
    {
        var casoDeUso = new GenerarCertificadoCasoDeUso(
            _mockServicioAffinity.Object, _mockServicioCatalogos.Object,
            _mockCatalogoCertificados.Object, _mockServicioImagenes.Object, _mockLogger.Object);

        _mockServicioAffinity
            .Setup(s => s.ObtenerPlantillasCertificadoAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<string>?)null);

        var request = CrearRequestBasico();
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
    }

    private static GenerarCertificadoRequest CrearRequestBasico()
    {
        return new GenerarCertificadoRequest(
            idEmpresa: null,
            idTipoCliente: 1,
            idPlan: 1,
            idTipoPago: 1,
            IdGrupoProducto: 1);
    }
}
