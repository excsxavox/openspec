using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Documentos.CasosDeUso;

/// <summary>
/// Pruebas unitarias para CrearDocumentoCasoDeUso.
/// </summary>
public class CrearDocumentoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDocumentoRepositorio> _mockDocumentoRepositorio;
    private readonly Mock<IVentaRepositorio> _mockVentaRepositorio;
    private readonly Mock<IActualizarNumeroCertificadoReportesServicio> _mockActualizarCertificado;
    private readonly Mock<IServicioBlobStorage> _mockBlobStorage;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<IObtenerNombreArchivoDigitalizacionServicio> _mockObtenerNombreArchivoDigitalizacion;
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;
    private readonly CrearDocumentoCasoDeUso _casoDeUso;

    public CrearDocumentoCasoDeUsoPruebasUnitarias()
    {
        _mockDocumentoRepositorio = new Mock<IDocumentoRepositorio>();
        _mockVentaRepositorio = new Mock<IVentaRepositorio>();
        _mockActualizarCertificado = new Mock<IActualizarNumeroCertificadoReportesServicio>();
        _mockBlobStorage = new Mock<IServicioBlobStorage>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockServicioCatalogos
            .Setup(s => s.ObtenerIdCatalogoDetallePorCodigoVariableAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("00000000-0000-0000-0000-000000000001");
        _mockObtenerNombreArchivoDigitalizacion = new Mock<IObtenerNombreArchivoDigitalizacionServicio>();
        _mockLoggerEventGrid = new Mock<ILoggerPort>();
        _mockObtenerNombreArchivoDigitalizacion
            .Setup(s => s.ObtenerNombreArchivoAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        _casoDeUso = new CrearDocumentoCasoDeUso(
            _mockDocumentoRepositorio.Object,
            _mockVentaRepositorio.Object,
            _mockActualizarCertificado.Object,
            _mockBlobStorage.Object,
            _mockServicioCatalogos.Object,
            _mockObtenerNombreArchivoDigitalizacion.Object,
            _mockLoggerEventGrid.Object);
    }

    [Fact]
    public void Constructor_ConDocumentoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearDocumentoCasoDeUso(null!, _mockVentaRepositorio.Object,
                _mockActualizarCertificado.Object, _mockBlobStorage.Object, _mockServicioCatalogos.Object, _mockObtenerNombreArchivoDigitalizacion.Object, _mockLoggerEventGrid.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConVentaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearDocumentoCasoDeUso(_mockDocumentoRepositorio.Object, null!,
                _mockActualizarCertificado.Object, _mockBlobStorage.Object, _mockServicioCatalogos.Object, _mockObtenerNombreArchivoDigitalizacion.Object, _mockLoggerEventGrid.Object));
        Assert.Equal("ventaRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioActualizarCertificadoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearDocumentoCasoDeUso(_mockDocumentoRepositorio.Object,
                _mockVentaRepositorio.Object, null!, _mockBlobStorage.Object, _mockServicioCatalogos.Object, _mockObtenerNombreArchivoDigitalizacion.Object, _mockLoggerEventGrid.Object));
        Assert.Equal("actualizarNumeroCertificadoServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConBlobStorageNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearDocumentoCasoDeUso(_mockDocumentoRepositorio.Object,
                _mockVentaRepositorio.Object, _mockActualizarCertificado.Object, null!, _mockServicioCatalogos.Object, _mockObtenerNombreArchivoDigitalizacion.Object, _mockLoggerEventGrid.Object));
        Assert.Equal("servicioBlobStorage", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtenerNombreArchivoDigitalizacionServicioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearDocumentoCasoDeUso(_mockDocumentoRepositorio.Object,
                _mockVentaRepositorio.Object, _mockActualizarCertificado.Object, _mockBlobStorage.Object, _mockServicioCatalogos.Object, null!, _mockLoggerEventGrid.Object));
        Assert.Equal("obtenerNombreArchivoDigitalizacionServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerEventGridNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearDocumentoCasoDeUso(_mockDocumentoRepositorio.Object,
                _mockVentaRepositorio.Object, _mockActualizarCertificado.Object, _mockBlobStorage.Object, _mockServicioCatalogos.Object, _mockObtenerNombreArchivoDigitalizacion.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarDocumentoCreado()
    {
        var idVenta = Guid.NewGuid();
        var request = new CrearDocumentoRequest(
            IdVentas: idVenta,
            IdCatTipoDocumento: "CERTIFICADO",
            NumeroCertificado: "CERT-001",
            Repositorio: "https://storage.ejemplo.com/certificado.pdf",
            NombreArchivo: "certificado.pdf",
            Extension: ".pdf",
            Tamanio: 1024,
            IdCatEstadoDocumento: "GENERADO",
            IdGeneradoPorUsuario: Guid.NewGuid(),
            FechaGeneracion: DateTime.UtcNow,
            ReferenciaExterna: null);

        var ventaActiva = new Venta { IdVentas = idVenta };
        ventaActiva.MarcarCreacion("test");

        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventaActiva);

        _mockDocumentoRepositorio
            .Setup(r => r.CrearAsync(It.IsAny<Documento>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Documento d, CancellationToken _) => d);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(idVenta, resultado.Valor!.Documento.IdVentas);
    }

    [Fact]
    public async Task EjecutarAsync_ConVentaConIdContratoAffinity_DeberiaIncluirNombreArchivoDigitalizacionEnRespuesta()
    {
        var idVenta = Guid.NewGuid();
        const int contractId = 12345;
        const string nombreArchivoEsperado = "certificado-digitalizacion-12345.pdf";
        var request = new CrearDocumentoRequest(
            IdVentas: idVenta,
            IdCatTipoDocumento: "CERTIFICADO",
            NumeroCertificado: "CERT-002",
            Repositorio: "https://storage.ejemplo.com/certificado2.pdf",
            NombreArchivo: "certificado2.pdf",
            Extension: ".pdf",
            Tamanio: 2048,
            IdCatEstadoDocumento: "GENERADO",
            IdGeneradoPorUsuario: Guid.NewGuid(),
            FechaGeneracion: DateTime.UtcNow,
            ReferenciaExterna: null);

        var ventaActiva = new Venta { IdVentas = idVenta, IdContratoAffinity = contractId };
        ventaActiva.MarcarCreacion("test");

        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventaActiva);

        _mockDocumentoRepositorio
            .Setup(r => r.CrearAsync(It.IsAny<Documento>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Documento d, CancellationToken _) => d);

        _mockObtenerNombreArchivoDigitalizacion
            .Setup(s => s.ObtenerNombreArchivoAsync(contractId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(nombreArchivoEsperado);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(nombreArchivoEsperado, resultado.Valor!.NombreArchivoDigitalizacion);
    }

    [Fact]
    public async Task EjecutarAsync_ConNombreArchivoVacio_DeberiaRetornarFallo()
    {
        var request = new CrearDocumentoRequest(
            IdVentas: Guid.NewGuid(),
            IdCatTipoDocumento: "CERTIFICADO",
            NumeroCertificado: null,
            Repositorio: "https://storage.ejemplo.com/test.pdf",
            NombreArchivo: "",
            Extension: ".pdf",
            Tamanio: 1024,
            IdCatEstadoDocumento: "GENERADO",
            IdGeneradoPorUsuario: Guid.NewGuid(),
            FechaGeneracion: null,
            ReferenciaExterna: null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("nombre del archivo", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConTamanioMenorOIgualACero_DeberiaRetornarFallo()
    {
        var request = new CrearDocumentoRequest(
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
    public async Task EjecutarAsync_ConVentaInexistente_DeberiaRetornarFallo()
    {
        var idVenta = Guid.NewGuid();
        var request = new CrearDocumentoRequest(
            IdVentas: idVenta,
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

        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Venta?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró la venta", resultado.Error);
    }

    /// <summary>
    /// El caso de uso actual no valida si la venta está inactiva (eliminada); con catálogo mockeado la creación sigue exitosa.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConVentaInactiva_DeberiaCompletarSinValidarInactiva()
    {
        var idVenta = Guid.NewGuid();
        var request = new CrearDocumentoRequest(
            IdVentas: idVenta,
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

        var ventaInactiva = new Venta { IdVentas = idVenta };
        ventaInactiva.MarcarCreacion("test");
        ventaInactiva.MarcarEliminacion("test");

        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventaInactiva);

        _mockDocumentoRepositorio
            .Setup(r => r.CrearAsync(It.IsAny<Documento>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Documento d, CancellationToken _) => d);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(idVenta, resultado.Valor!.Documento.IdVentas);
    }
}
