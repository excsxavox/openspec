using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.CasosDeUso;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Constantes;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Repositorios;

namespace SaludSa.Digitalizacion.Core.PruebasUnitarias.BlobStorage.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="CrearEstructuraCarpetasDigitalizacionCasoDeUso"/>.
/// </summary>
public class CrearEstructuraCarpetasDigitalizacionCasoDeUsoPruebasUnitarias
{
    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearEstructuraCarpetasDigitalizacionCasoDeUso(null!, new Mock<ILoggerPort>().Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearEstructuraCarpetasDigitalizacionCasoDeUso(new Mock<IBlobStorageRepositorio>().Object, null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConNombreVacio_DeberiaRetornarFallo()
    {
        var casoDeUso = new CrearEstructuraCarpetasDigitalizacionCasoDeUso(
            new Mock<IBlobStorageRepositorio>().Object,
            new Mock<ILoggerPort>().Object);

        var r = await casoDeUso.EjecutarAsync("  ", cancellationToken: CancellationToken.None);

        Assert.True(r.EsFallido);
        Assert.Contains("requerido", r.Error ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoTodoNuevo_DeberiaCrearTresMarcadoresYRetornarDto()
    {
        var mockRepo = new Mock<IBlobStorageRepositorio>();
        mockRepo.Setup(x => x.ExisteAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        mockRepo.Setup(x => x.CrearAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<byte[]>(),
                It.IsAny<string?>(),
                It.IsAny<Dictionary<string, string>?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync("uri");

        var casoDeUso = new CrearEstructuraCarpetasDigitalizacionCasoDeUso(
            mockRepo.Object,
            new Mock<ILoggerPort>().Object);

        var r = await casoDeUso.EjecutarAsync("MiRaiz", contenedor: null, nombreConexion: null, CancellationToken.None);

        Assert.False(r.EsFallido);
        Assert.NotNull(r.Valor);
        Assert.Equal("MiRaiz", r.Valor!.NombreCarpetaRaizSanitizado);
        Assert.Equal(3, r.Valor.RutasMarcadoresCreadas.Count);
        Assert.Empty(r.Valor.RutasMarcadoresExistentes);
        mockRepo.Verify(x => x.CrearAsync(
                EstructuraCarpetasDigitalizacionConstantes.CONTENEDOR_POR_DEFECTO,
                It.IsAny<string>(),
                It.Is<byte[]>(b => b.Length == 0),
                EstructuraCarpetasDigitalizacionConstantes.TIPO_CONTENIDO_MARCADOR,
                It.IsAny<Dictionary<string, string>>(),
                null,
                It.IsAny<CancellationToken>()),
            Times.Exactly(3));
    }

    [Fact]
    public async Task EjecutarAsync_CuandoMarcadoresYaExisten_NoLlamaCrearYListaExistentes()
    {
        var mockRepo = new Mock<IBlobStorageRepositorio>();
        mockRepo.Setup(x => x.ExisteAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var casoDeUso = new CrearEstructuraCarpetasDigitalizacionCasoDeUso(
            mockRepo.Object,
            new Mock<ILoggerPort>().Object);

        var r = await casoDeUso.EjecutarAsync("Existente", cancellationToken: CancellationToken.None);

        Assert.False(r.EsFallido);
        Assert.Equal(3, r.Valor!.RutasMarcadoresExistentes.Count);
        Assert.Empty(r.Valor.RutasMarcadoresCreadas);
        mockRepo.Verify(x => x.CrearAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<byte[]>(),
                It.IsAny<string?>(),
                It.IsAny<Dictionary<string, string>?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConContenedorExplicito_DeberiaUsarContenedorTrimeado()
    {
        var mockRepo = new Mock<IBlobStorageRepositorio>();
        mockRepo.Setup(x => x.ExisteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        mockRepo.Setup(x => x.CrearAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<byte[]>(),
                It.IsAny<string?>(),
                It.IsAny<Dictionary<string, string>?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync("u");

        var casoDeUso = new CrearEstructuraCarpetasDigitalizacionCasoDeUso(
            mockRepo.Object,
            new Mock<ILoggerPort>().Object);

        await casoDeUso.EjecutarAsync("z", contenedor: "  personal  ", cancellationToken: CancellationToken.None);

        mockRepo.Verify(x => x.ExisteAsync("personal", It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoRepositorioFalla_DeberiaLoguearYRetornarFallo()
    {
        var mockRepo = new Mock<IBlobStorageRepositorio>();
        mockRepo.Setup(x => x.ExisteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("red"));

        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new CrearEstructuraCarpetasDigitalizacionCasoDeUso(mockRepo.Object, mockLogger.Object);

        var r = await casoDeUso.EjecutarAsync("ok", cancellationToken: CancellationToken.None);

        Assert.True(r.EsFallido);
        Assert.Contains("red", r.Error ?? string.Empty, StringComparison.Ordinal);
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al crear estructura", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<IOException>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public void CrearEstructuraCarpetasDigitalizacionResultadoDto_PropiedadesPorDefecto()
    {
        var dto = new SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos.CrearEstructuraCarpetasDigitalizacionResultadoDto
        {
            NombreCarpetaRaizSanitizado = "n",
            RutasMarcadoresCreadas = new List<string> { "a" },
            RutasMarcadoresExistentes = new List<string> { "b" }
        };

        Assert.Equal("n", dto.NombreCarpetaRaizSanitizado);
        Assert.Single(dto.RutasMarcadoresCreadas);
        Assert.Single(dto.RutasMarcadoresExistentes);
    }
}
