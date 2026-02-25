using Microsoft.Extensions.Hosting;
using Moq;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="LectorContenidoConfiguracionLocal"/>.
/// </summary>
public class LectorContenidoConfiguracionLocalPruebasUnitarias
{
    #region Constructor

    [Fact]
    public void Constructor_ConHostEnvironmentNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LectorContenidoConfiguracionLocal(null!));
        Assert.Equal("hostEnvironment", ex.ParamName);
    }

    #endregion

    #region ObtenerContenidoAsync - Validación de argumentos

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ObtenerContenidoAsync_ConRutaNulaOVacia_DeberiaLanzarArgumentException(string? ruta)
    {
        var mockEnv = new Mock<IHostEnvironment>();
        mockEnv.Setup(e => e.ContentRootPath).Returns(Path.GetTempPath());
        var sut = new LectorContenidoConfiguracionLocal(mockEnv.Object);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            sut.ObtenerContenidoAsync(ruta!));

        Assert.Equal("rutaRelativa", ex.ParamName);
        Assert.Contains("no puede ser nula o vacía", ex.Message);
    }

    #endregion

    #region ObtenerContenidoAsync - Archivo existe en ContentRootPath/Configuraciones

    [Fact]
    public async Task ObtenerContenidoAsync_CuandoArchivoExisteEnRutaEjecucion_DeberiaRetornarContenido()
    {
        var dirTemp = Path.Combine(Path.GetTempPath(), "LectorContenidoLocalTests_" + Guid.NewGuid().ToString("N")[..8]);
        var carpetaConfig = Path.Combine(dirTemp, "Configuraciones", "NuevaVenta");
        Directory.CreateDirectory(carpetaConfig);
        var archivo = Path.Combine(carpetaConfig, "consultar-cliente-config.json");
        const string contenidoEsperado = "{\"campo\": \"valor\"}";
        await File.WriteAllTextAsync(archivo, contenidoEsperado);

        try
        {
            var mockEnv = new Mock<IHostEnvironment>();
            mockEnv.Setup(e => e.ContentRootPath).Returns(dirTemp);
            var sut = new LectorContenidoConfiguracionLocal(mockEnv.Object);

            var resultado = await sut.ObtenerContenidoAsync("NuevaVenta/consultar-cliente-config.json");

            Assert.Equal(contenidoEsperado, resultado);
        }
        finally
        {
            if (Directory.Exists(dirTemp))
            {
                Directory.Delete(dirTemp, true);
            }
        }
    }

    [Fact]
    public async Task ObtenerContenidoAsync_ConRutaRelativaConBarrasNormales_DeberiaNormalizarYLeer()
    {
        var dirTemp = Path.Combine(Path.GetTempPath(), "LectorContenidoLocalTests_" + Guid.NewGuid().ToString("N")[..8]);
        var carpetaConfig = Path.Combine(dirTemp, "Configuraciones", "NuevaVenta", "formularios");
        Directory.CreateDirectory(carpetaConfig);
        var archivo = Path.Combine(carpetaConfig, "datos-bien.json");
        const string contenidoEsperado = "{\"secciones\": []}";
        await File.WriteAllTextAsync(archivo, contenidoEsperado);

        try
        {
            var mockEnv = new Mock<IHostEnvironment>();
            mockEnv.Setup(e => e.ContentRootPath).Returns(dirTemp);
            var sut = new LectorContenidoConfiguracionLocal(mockEnv.Object);

            var resultado = await sut.ObtenerContenidoAsync("NuevaVenta/formularios/datos-bien.json");

            Assert.Equal(contenidoEsperado, resultado);
        }
        finally
        {
            if (Directory.Exists(dirTemp))
            {
                Directory.Delete(dirTemp, true);
            }
        }
    }

    #endregion

    #region ObtenerContenidoAsync - Archivo no existe

    [Fact]
    public async Task ObtenerContenidoAsync_CuandoArchivoNoExiste_DeberiaLanzarFileNotFoundException()
    {
        var mockEnv = new Mock<IHostEnvironment>();
        mockEnv.Setup(e => e.ContentRootPath).Returns(Path.GetTempPath());
        var sut = new LectorContenidoConfiguracionLocal(mockEnv.Object);

        var ex = await Assert.ThrowsAsync<FileNotFoundException>(() =>
            sut.ObtenerContenidoAsync("NuevaVenta/archivo-inexistente.json"));

        Assert.Contains("No se encontró el archivo de configuración", ex.Message);
        Assert.Contains("archivo-inexistente.json", ex.Message);
    }

    #endregion
}
