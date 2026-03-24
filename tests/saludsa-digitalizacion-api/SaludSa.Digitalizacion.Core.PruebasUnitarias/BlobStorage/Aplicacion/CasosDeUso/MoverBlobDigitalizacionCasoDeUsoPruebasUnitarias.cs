using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.CasosDeUso;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Constantes;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Repositorios;

namespace SaludSa.Digitalizacion.Core.PruebasUnitarias.BlobStorage.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="MoverBlobDigitalizacionCasoDeUso"/>.
/// </summary>
public class MoverBlobDigitalizacionCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IBlobStorageRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly MoverBlobDigitalizacionCasoDeUso _casoDeUso;

    public MoverBlobDigitalizacionCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IBlobStorageRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new MoverBlobDigitalizacionCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new MoverBlobDigitalizacionCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new MoverBlobDigitalizacionCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConNombreCarpetaRaizVacio_DeberiaRetornarValidacion()
    {
        var dto = new MoverBlobDigitalizacionDto
        {
            NombreCarpetaRaiz = "  ",
            CarpetaOrigen = EstructuraCarpetasDigitalizacionConstantes.CARPETA_DESTINO,
            CarpetaDestino = EstructuraCarpetasDigitalizacionConstantes.CARPETA_ELIMINADOS,
            RutaRelativaBlob = "a.pdf"
        };

        var r = await _casoDeUso.EjecutarAsync(dto);

        Assert.False(r.EsExitoso);
        Assert.Equal(MoverBlobDigitalizacionFalloCategoria.Validacion, r.CategoriaFallo);
    }

    [Fact]
    public async Task EjecutarAsync_ConTransicionNoPermitida_DeberiaRetornarValidacion()
    {
        var dto = new MoverBlobDigitalizacionDto
        {
            NombreCarpetaRaiz = "Digitalizacion_X",
            CarpetaOrigen = EstructuraCarpetasDigitalizacionConstantes.CARPETA_ELIMINADOS,
            CarpetaDestino = EstructuraCarpetasDigitalizacionConstantes.CARPETA_DESTINO,
            RutaRelativaBlob = "a.pdf"
        };

        var r = await _casoDeUso.EjecutarAsync(dto);

        Assert.False(r.EsExitoso);
        Assert.Equal(MoverBlobDigitalizacionFalloCategoria.Validacion, r.CategoriaFallo);
        Assert.Contains("No está permitido", r.Mensaje);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoOrigenNoExiste_DeberiaRetornarOrigenNoExiste()
    {
        var raiz = "CarpetaSponsor";
        var rel = "guid_archivo.pdf";
        var origen = $"{raiz}/{EstructuraCarpetasDigitalizacionConstantes.CARPETA_DESTINO}/{rel}";
        var dto = new MoverBlobDigitalizacionDto
        {
            NombreCarpetaRaiz = raiz,
            CarpetaOrigen = EstructuraCarpetasDigitalizacionConstantes.CARPETA_DESTINO,
            CarpetaDestino = EstructuraCarpetasDigitalizacionConstantes.CARPETA_ELIMINADOS,
            RutaRelativaBlob = rel,
            Contenedor = "certificados"
        };

        _mockRepositorio
            .Setup(x => x.ExisteAsync("certificados", origen, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var r = await _casoDeUso.EjecutarAsync(dto);

        Assert.False(r.EsExitoso);
        Assert.Equal(MoverBlobDigitalizacionFalloCategoria.OrigenNoExiste, r.CategoriaFallo);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoDestinoYaExiste_DeberiaRetornarDestinoExiste()
    {
        var raiz = "CarpetaSponsor";
        var rel = "guid_archivo.pdf";
        var origen = $"{raiz}/{EstructuraCarpetasDigitalizacionConstantes.CARPETA_DESTINO}/{rel}";
        var destino = $"{raiz}/{EstructuraCarpetasDigitalizacionConstantes.CARPETA_ELIMINADOS}/{rel}";
        var dto = new MoverBlobDigitalizacionDto
        {
            NombreCarpetaRaiz = raiz,
            CarpetaOrigen = EstructuraCarpetasDigitalizacionConstantes.CARPETA_DESTINO,
            CarpetaDestino = EstructuraCarpetasDigitalizacionConstantes.CARPETA_ELIMINADOS,
            RutaRelativaBlob = rel,
            Contenedor = "certificados"
        };

        _mockRepositorio
            .Setup(x => x.ExisteAsync("certificados", origen, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockRepositorio
            .Setup(x => x.ExisteAsync("certificados", destino, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var r = await _casoDeUso.EjecutarAsync(dto);

        Assert.False(r.EsExitoso);
        Assert.Equal(MoverBlobDigitalizacionFalloCategoria.DestinoExiste, r.CategoriaFallo);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoMovimientoExitoso_DeberiaRetornarExitoYUri()
    {
        var raiz = "CarpetaSponsor";
        var rel = "guid_archivo.pdf";
        var origen = $"{raiz}/{EstructuraCarpetasDigitalizacionConstantes.CARPETA_DESTINO}/{rel}";
        var destino = $"{raiz}/{EstructuraCarpetasDigitalizacionConstantes.CARPETA_ELIMINADOS}/{rel}";
        const string uriDestino = "https://storage/blob";
        var dto = new MoverBlobDigitalizacionDto
        {
            NombreCarpetaRaiz = raiz,
            CarpetaOrigen = EstructuraCarpetasDigitalizacionConstantes.CARPETA_DESTINO,
            CarpetaDestino = EstructuraCarpetasDigitalizacionConstantes.CARPETA_ELIMINADOS,
            RutaRelativaBlob = rel,
            Contenedor = "certificados"
        };

        _mockRepositorio
            .Setup(x => x.ExisteAsync("certificados", origen, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockRepositorio
            .Setup(x => x.ExisteAsync("certificados", destino, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _mockRepositorio
            .Setup(x => x.MoverEnMismoContenedorAsync("certificados", origen, destino, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(uriDestino);

        var r = await _casoDeUso.EjecutarAsync(dto);

        Assert.True(r.EsExitoso);
        Assert.NotNull(r.Valor);
        Assert.Equal("certificados", r.Valor.Contenedor);
        Assert.Equal(origen, r.Valor.NombreBlobOrigen);
        Assert.Equal(destino, r.Valor.NombreBlobDestino);
        Assert.Equal(uriDestino, r.Valor.UriDestino);
    }
}
