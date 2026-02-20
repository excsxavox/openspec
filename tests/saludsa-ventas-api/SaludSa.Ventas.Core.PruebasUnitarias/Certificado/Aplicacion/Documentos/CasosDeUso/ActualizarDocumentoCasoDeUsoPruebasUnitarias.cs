using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Documentos.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ActualizarDocumentoCasoDeUso.
/// </summary>
public class ActualizarDocumentoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDocumentoRepositorio> _mockRepositorio;
    private readonly Mock<IActualizarNumeroCertificadoReportesServicio> _mockActualizarCertificado;
    private readonly Mock<ILogger<ActualizarDocumentoCasoDeUso>> _mockLogger;
    private readonly ActualizarDocumentoCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias
    /// </summary>
    public ActualizarDocumentoCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IDocumentoRepositorio>();
        _mockActualizarCertificado = new Mock<IActualizarNumeroCertificadoReportesServicio>();
        _mockLogger = new Mock<ILogger<ActualizarDocumentoCasoDeUso>>();
        _casoDeUso = new ActualizarDocumentoCasoDeUso(
            _mockRepositorio.Object,
            _mockActualizarCertificado.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarDocumentoCasoDeUso(null!, _mockActualizarCertificado.Object, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioActualizarCertificadoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarDocumentoCasoDeUso(_mockRepositorio.Object, null!, _mockLogger.Object));
        Assert.Equal("actualizarNumeroCertificadoServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarDocumentoCasoDeUso(_mockRepositorio.Object, _mockActualizarCertificado.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarDocumentoActualizado()
    {
        var idDocumento = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var request = new ActualizarDocumentoRequest(
            IdDocumentos: idDocumento,
            IdVentas: idVenta,
            IdCatTipoDocumento: "CERTIFICADO",
            NumeroCertificado: "CERT-001",
            Repositorio: "https://storage.ejemplo.com/cert.pdf",
            NombreArchivo: "cert.pdf",
            Extension: ".pdf",
            Tamanio: 2048,
            IdCatEstadoDocumento: "GENERADO",
            IdGeneradoPorUsuario: Guid.NewGuid(),
            FechaGeneracion: DateTime.UtcNow,
            ReferenciaExterna: null);

        var documentoExistente = new Documento { IdDocumentos = idDocumento, IdVentas = idVenta };
        documentoExistente.MarcarCreacion("test");

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idDocumento, It.IsAny<CancellationToken>()))
            .ReturnsAsync(documentoExistente);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(idDocumento, It.IsAny<CancellationToken>()))
            .ReturnsAsync(documentoExistente);

        _mockRepositorio
            .Setup(r => r.ActualizarAsync(It.IsAny<Documento>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Documento d, CancellationToken _) => d);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(idVenta, resultado.Valor!.Documento.IdVentas);
    }

    [Fact]
    public async Task EjecutarAsync_ConTamanioMenorOIgualACero_DeberiaRetornarFallo()
    {
        var request = new ActualizarDocumentoRequest(
            IdDocumentos: Guid.NewGuid(),
            IdVentas: Guid.NewGuid(),
            IdCatTipoDocumento: "CERTIFICADO",
            NumeroCertificado: null,
            Repositorio: "https://storage.ejemplo.com/test.pdf",
            NombreArchivo: "test.pdf",
            Extension: ".pdf",
            Tamanio: 0,
            IdCatEstadoDocumento: "GENERADO",
            IdGeneradoPorUsuario: Guid.NewGuid(),
            FechaGeneracion: null,
            ReferenciaExterna: null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("tamaño", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConDocumentoInexistente_DeberiaRetornarFallo()
    {
        var idDocumento = Guid.NewGuid();
        var request = new ActualizarDocumentoRequest(
            IdDocumentos: idDocumento,
            IdVentas: Guid.NewGuid(),
            IdCatTipoDocumento: "CERTIFICADO",
            NumeroCertificado: null,
            Repositorio: "https://storage.ejemplo.com/test.pdf",
            NombreArchivo: "test.pdf",
            Extension: ".pdf",
            Tamanio: 1024,
            IdCatEstadoDocumento: "GENERADO",
            IdGeneradoPorUsuario: Guid.NewGuid(),
            FechaGeneracion: null,
            ReferenciaExterna: null);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idDocumento, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Documento?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró el documento", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionGeneral_DeberiaRetornarFallo()
    {
        var idDocumento = Guid.NewGuid();
        var request = new ActualizarDocumentoRequest(
            IdDocumentos: idDocumento,
            IdVentas: Guid.NewGuid(),
            IdCatTipoDocumento: "CERTIFICADO",
            NumeroCertificado: null,
            Repositorio: "https://storage.ejemplo.com/test.pdf",
            NombreArchivo: "test.pdf",
            Extension: ".pdf",
            Tamanio: 1024,
            IdCatEstadoDocumento: "GENERADO",
            IdGeneradoPorUsuario: Guid.NewGuid(),
            FechaGeneracion: null,
            ReferenciaExterna: null);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idDocumento, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al actualizar documento", resultado.Error);
    }
}
