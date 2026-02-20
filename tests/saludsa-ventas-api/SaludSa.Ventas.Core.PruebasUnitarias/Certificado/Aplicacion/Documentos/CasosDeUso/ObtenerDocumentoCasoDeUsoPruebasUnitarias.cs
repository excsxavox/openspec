using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Documentos.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ObtenerDocumentoCasoDeUso.
/// </summary>
public class ObtenerDocumentoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDocumentoRepositorio> _mockRepositorio;
    private readonly Mock<ILogger<ObtenerDocumentoCasoDeUso>> _mockLogger;
    private readonly ObtenerDocumentoCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias
    /// </summary>
    public ObtenerDocumentoCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IDocumentoRepositorio>();
        _mockLogger = new Mock<ILogger<ObtenerDocumentoCasoDeUso>>();
        _casoDeUso = new ObtenerDocumentoCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDocumentoCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDocumentoCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConDocumentoExistente_DeberiaRetornarDocumento()
    {
        var idDocumento = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var request = new ObtenerDocumentoRequest(IdDocumentos: idDocumento);

        var documento = new Documento
        {
            IdDocumentos = idDocumento,
            IdVentas = idVenta,
            IdCatTipoDocumento = "CERTIFICADO",
            NombreArchivo = "cert.pdf",
            Extension = ".pdf",
            Tamanio = 1024,
            IdCatEstadoDocumento = "GENERADO",
            Repositorio = "https://storage.ejemplo.com/cert.pdf"
        };
        documento.MarcarCreacion("test");

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idDocumento, It.IsAny<CancellationToken>()))
            .ReturnsAsync(documento);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(idDocumento, resultado.Valor!.Documento.IdDocumentos);
    }

    [Fact]
    public async Task EjecutarAsync_ConDocumentoInexistente_DeberiaRetornarFallo()
    {
        var idDocumento = Guid.NewGuid();
        var request = new ObtenerDocumentoRequest(IdDocumentos: idDocumento);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idDocumento, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Documento?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró el documento", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionGeneral_DeberiaRetornarFallo()
    {
        var idDocumento = Guid.NewGuid();
        var request = new ObtenerDocumentoRequest(IdDocumentos: idDocumento);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idDocumento, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al obtener documento", resultado.Error);
    }
}
