using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Digitalizacion.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="CrearEstructuraCarpetasBlobDigitalizacionCasoDeUso"/>.
/// </summary>
public class CrearEstructuraCarpetasBlobDigitalizacionCasoDeUsoPruebasUnitarias
{
    [Fact]
    public void Constructor_ConServicioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearEstructuraCarpetasBlobDigitalizacionCasoDeUso(
                null!,
                new Mock<ILoggerPort>().Object));

        Assert.Equal("servicioEstructuraBlob", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearEstructuraCarpetasBlobDigitalizacionCasoDeUso(
                new Mock<ICrearEstructuraVirtualBlobDigitalizacionServicio>().Object,
                null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConNombreRaizVacio_DeberiaRetornarFallo()
    {
        var casoDeUso = new CrearEstructuraCarpetasBlobDigitalizacionCasoDeUso(
            new Mock<ICrearEstructuraVirtualBlobDigitalizacionServicio>().Object,
            new Mock<ILoggerPort>().Object);

        var resultado = await casoDeUso.EjecutarAsync(new CrearEstructuraCarpetasBlobDigitalizacionRequest("   "));

        Assert.True(resultado.EsFallido);
        Assert.Contains("requerido", resultado.Error ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoServicioExitoso_DeberiaRetornarExitoConRespuesta()
    {
        var mockServicio = new Mock<ICrearEstructuraVirtualBlobDigitalizacionServicio>();
        var creadas = new List<string> { "raiz/ACTUALIZADOS/.estructura" };
        var existentes = new List<string> { "raiz/DESTINO/.estructura" };
        mockServicio
            .Setup(s => s.CrearEstructuraAsync("acme", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CrearEstructuraVirtualBlobDigitalizacionSalida(creadas, existentes));

        var casoDeUso = new CrearEstructuraCarpetasBlobDigitalizacionCasoDeUso(
            mockServicio.Object,
            new Mock<ILoggerPort>().Object);

        var resultado = await casoDeUso.EjecutarAsync(new CrearEstructuraCarpetasBlobDigitalizacionRequest("  acme  "));

        Assert.False(resultado.EsFallido);
        Assert.NotNull(resultado.Valor);
        Assert.Equal("acme", resultado.Valor!.NombreCarpetaRaizSanitizado);
        Assert.Same(creadas, resultado.Valor.RutasMarcadoresCreadas);
        Assert.Same(existentes, resultado.Valor.RutasMarcadoresExistentes);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoServicioLanzaErrorOperacionException_DeberiaRetornarFalloConMensajeDominio()
    {
        var mockServicio = new Mock<ICrearEstructuraVirtualBlobDigitalizacionServicio>();
        mockServicio
            .Setup(s => s.CrearEstructuraAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ErrorOperacionException("Blob no disponible"));

        var casoDeUso = new CrearEstructuraCarpetasBlobDigitalizacionCasoDeUso(
            mockServicio.Object,
            new Mock<ILoggerPort>().Object);

        var resultado = await casoDeUso.EjecutarAsync(new CrearEstructuraCarpetasBlobDigitalizacionRequest("x"));

        Assert.True(resultado.EsFallido);
        Assert.Equal("Blob no disponible", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoServicioLanzaOtraExcepcion_DeberiaRetornarFalloGenericoYLoguear()
    {
        var mockServicio = new Mock<ICrearEstructuraVirtualBlobDigitalizacionServicio>();
        mockServicio
            .Setup(s => s.CrearEstructuraAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("timeout"));

        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new CrearEstructuraCarpetasBlobDigitalizacionCasoDeUso(
            mockServicio.Object,
            mockLogger.Object);

        var resultado = await casoDeUso.EjecutarAsync(new CrearEstructuraCarpetasBlobDigitalizacionRequest("tenant"));

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se pudo crear la estructura", resultado.Error ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al crear estructura", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>()),
            Times.Once);
    }
}
