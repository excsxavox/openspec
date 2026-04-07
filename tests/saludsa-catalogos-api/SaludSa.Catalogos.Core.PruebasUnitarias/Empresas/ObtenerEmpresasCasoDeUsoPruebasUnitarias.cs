using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.Empresas;

/// <summary>
/// Pruebas unitarias para ObtenerEmpresasCasoDeUso (delega en ObtenerCatalogoDinamicoCasoDeUso).
/// </summary>
public class ObtenerEmpresasCasoDeUsoPruebasUnitarias
{
    [Fact]
    public void Constructor_DeberiaInstanciarseCorrectamente()
    {
        var mockCatalogo = new Mock<IObtenerCatalogoDinamicoCasoDeUso>();
        var casoDeUso = new ObtenerEmpresasCasoDeUso(mockCatalogo.Object);
        Assert.NotNull(casoDeUso);
    }

    [Fact]
    public async Task EjecutarAsync_DeberiaDelegarEnCatalogoDinamicoConTipoEmpresas()
    {
        var request = new ObtenerEmpresasRequest(ClassificationId: 4, SoloActivos: true);
        var resultadoEsperado = new ObtenerCatalogoDinamicoResultado(
            Exitoso: true,
            Datos: new List<object>(),
            Mensaje: "empresas obtenidos exitosamente");

        var mockCatalogo = new Mock<IObtenerCatalogoDinamicoCasoDeUso>();
        ObtenerCatalogoDinamicoRequest? requestCapturado = null;
        mockCatalogo
            .Setup(c => c.EjecutarAsync(It.IsAny<ObtenerCatalogoDinamicoRequest>(), It.IsAny<CancellationToken>()))
            .Callback<ObtenerCatalogoDinamicoRequest, CancellationToken>((r, _) => requestCapturado = r)
            .ReturnsAsync(resultadoEsperado);

        var casoDeUso = new ObtenerEmpresasCasoDeUso(mockCatalogo.Object);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.Equal(resultadoEsperado, resultado);
        Assert.NotNull(requestCapturado);
        Assert.Equal("empresas", requestCapturado.TipoCatalogo);
        Assert.True(requestCapturado.SoloActivos);
        Assert.Equal(4, requestCapturado.ClassificationId);
    }

    [Fact]
    public async Task EjecutarAsync_ConSoloActivosFalse_DeberiaPasarSoloActivosFalse()
    {
        var request = new ObtenerEmpresasRequest(ClassificationId: null, SoloActivos: false);
        var mockCatalogo = new Mock<IObtenerCatalogoDinamicoCasoDeUso>();
        ObtenerCatalogoDinamicoRequest? requestCapturado = null;
        mockCatalogo
            .Setup(c => c.EjecutarAsync(It.IsAny<ObtenerCatalogoDinamicoRequest>(), It.IsAny<CancellationToken>()))
            .Callback<ObtenerCatalogoDinamicoRequest, CancellationToken>((r, _) => requestCapturado = r)
            .ReturnsAsync(new ObtenerCatalogoDinamicoResultado(Exitoso: true, Datos: new List<object>()));

        var casoDeUso = new ObtenerEmpresasCasoDeUso(mockCatalogo.Object);
        await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(requestCapturado);
        Assert.False(requestCapturado.SoloActivos);
    }

    [Fact]
    public async Task EjecutarAsync_ConSoloActivosNull_DeberiaDefaultTrueEnRequestDinamico()
    {
        var request = new ObtenerEmpresasRequest(ClassificationId: 2, SoloActivos: null);
        var mockCatalogo = new Mock<IObtenerCatalogoDinamicoCasoDeUso>();
        ObtenerCatalogoDinamicoRequest? capturado = null;
        mockCatalogo
            .Setup(c => c.EjecutarAsync(It.IsAny<ObtenerCatalogoDinamicoRequest>(), It.IsAny<CancellationToken>()))
            .Callback<ObtenerCatalogoDinamicoRequest, CancellationToken>((r, _) => capturado = r)
            .ReturnsAsync(new ObtenerCatalogoDinamicoResultado(Exitoso: true, Datos: new List<object>()));

        var casoDeUso = new ObtenerEmpresasCasoDeUso(mockCatalogo.Object);
        await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(capturado);
        Assert.True(capturado.SoloActivos);
        Assert.Equal(2, capturado.ClassificationId);
    }
}
