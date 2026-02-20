using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Documentos.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarDocumentosCasoDeUso.
/// </summary>
public class ConsultarDocumentosCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDocumentoRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarDocumentosCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias
    /// </summary>
    public ConsultarDocumentosCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IDocumentoRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarDocumentosCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDocumentosCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDocumentosCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarTodosLosDocumentos()
    {
        var idVenta = Guid.NewGuid();
        var request = new ConsultarDocumentosRequest(IdVentas: idVenta);

        var documento = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = idVenta,
            IdCatTipoDocumento = "CERTIFICADO",
            NombreArchivo = "test.pdf",
            Extension = ".pdf",
            Tamanio = 1024,
            IdCatEstadoDocumento = "GENERADO",
            Repositorio = "https://storage.ejemplo.com/test.pdf"
        };
        documento.MarcarCreacion("test");

        _mockRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarDocumentosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento> { documento });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.True(resultado.Datos.Count > 0);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarDocumentosPaginados()
    {
        var idVenta = Guid.NewGuid();
        var request = new ConsultarDocumentosRequest(IdVentas: idVenta);

        var documento = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = idVenta,
            IdCatTipoDocumento = "CERTIFICADO",
            NombreArchivo = "test.pdf",
            Extension = ".pdf",
            Tamanio = 1024,
            IdCatEstadoDocumento = "GENERADO",
            Repositorio = "https://storage.ejemplo.com/test.pdf"
        };
        documento.MarcarCreacion("test");

        _mockRepositorio
            .Setup(r => r.ConsultarAsync(It.IsAny<ConsultarDocumentosFiltros>(), 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Documento> { documento }, 1));

        var resultado = await _casoDeUso.EjecutarAsync(request, pagina: 1, tamanoPagina: 10);

        Assert.NotNull(resultado);
        Assert.True(resultado.Datos.Count > 0);
    }

    [Fact]
    public async Task EjecutarAsync_SinResultados_DeberiaRetornarListaVacia()
    {
        var request = new ConsultarDocumentosRequest(IdVentas: Guid.NewGuid());

        _mockRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarDocumentosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento>());

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(0, resultado.Datos.Count);
    }
}
