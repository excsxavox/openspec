using SaludSa.Ventas.Core.Digitalizacion.Dominio;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Constantes;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Digitalizacion.Dominio;

/// <summary>
/// Pruebas unitarias para <see cref="RutaBlobDigitalizacionCertificado"/>.
/// </summary>
public class RutaBlobDigitalizacionCertificadoPruebasUnitarias
{
    [Fact]
    public void ExtraerRutaBlobDesdeUrl_ConUrlAzureValida_DeberiaRetornarRutaSinContenedor()
    {
        var url = "https://cuenta.blob.core.windows.net/certificados/Digitalizacion_Banco/DESTINO/guid_nom.pdf";

        var ruta = RutaBlobDigitalizacionCertificado.ExtraerRutaBlobDesdeUrl(url);

        Assert.Equal("Digitalizacion_Banco/DESTINO/guid_nom.pdf", ruta);
    }

    [Fact]
    public void ExtraerRutaBlobDesdeUrl_ConUrlInvalida_DeberiaRetornarNull()
    {
        Assert.Null(RutaBlobDigitalizacionCertificado.ExtraerRutaBlobDesdeUrl("no-es-url"));
    }

    [Fact]
    public void IntentarResolverMoverHaciaEliminados_ConRutaEnDestino_DeberiaRetornarParametros()
    {
        const string ruta = "Digitalizacion_Banco/DESTINO/sub/archivo.pdf";

        var ok = RutaBlobDigitalizacionCertificado.IntentarResolverMoverHaciaEliminados(
            ruta,
            out var raiz,
            out var carpetaOrigen,
            out var relativa);

        Assert.True(ok);
        Assert.Equal("Digitalizacion_Banco", raiz);
        Assert.Equal(EstructuraBlobDigitalizacionConstantes.CARPETA_DESTINO, carpetaOrigen);
        Assert.Equal("sub/archivo.pdf", relativa);
    }

    [Fact]
    public void IntentarResolverMoverHaciaEliminados_ConRutaEnActualizados_DeberiaRetornarParametros()
    {
        const string ruta = "Digitalizacion_Banco/ACTUALIZADOS/archivo.pdf";

        var ok = RutaBlobDigitalizacionCertificado.IntentarResolverMoverHaciaEliminados(
            ruta,
            out var raiz,
            out var carpetaOrigen,
            out var relativa);

        Assert.True(ok);
        Assert.Equal("Digitalizacion_Banco", raiz);
        Assert.Equal(EstructuraBlobDigitalizacionConstantes.CARPETA_ACTUALIZADOS, carpetaOrigen);
        Assert.Equal("archivo.pdf", relativa);
    }

    [Fact]
    public void IntentarResolverMoverHaciaEliminados_ConRutaYaEnEliminados_DeberiaRetornarFalse()
    {
        const string ruta = "Digitalizacion_Banco/ELIMINADOS/archivo.pdf";

        var ok = RutaBlobDigitalizacionCertificado.IntentarResolverMoverHaciaEliminados(
            ruta,
            out _,
            out _,
            out _);

        Assert.False(ok);
    }

    [Fact]
    public void IntentarResolverMoverHaciaEliminados_ConRutaSinCarpetaEstandar_DeberiaRetornarFalse()
    {
        const string ruta = "otra/carpeta/archivo.pdf";

        var ok = RutaBlobDigitalizacionCertificado.IntentarResolverMoverHaciaEliminados(
            ruta,
            out _,
            out _,
            out _);

        Assert.False(ok);
    }
}
