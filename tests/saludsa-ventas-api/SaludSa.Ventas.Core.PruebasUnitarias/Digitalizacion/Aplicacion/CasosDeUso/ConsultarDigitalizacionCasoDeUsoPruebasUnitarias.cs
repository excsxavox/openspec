using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Digitalizacion.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarDigitalizacionCasoDeUso"/>.
/// </summary>
public class ConsultarDigitalizacionCasoDeUsoPruebasUnitarias
{
    [Fact]
    public void Constructor_ConConsultarVentasConClienteCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var intervinienteRepo = new Mock<IIntervinienteRepositorio>().Object;
        var clienteRepo = new Mock<IClienteRepositorio>().Object;
        var documentoRepo = new Mock<IDocumentoRepositorio>().Object;
        var servicioCatalogos = new Mock<IServicioCatalogos>().Object;
        var conversionServicio = new Mock<IConversionCodigosAffinityServicio>().Object;
        var logger = new Mock<ILoggerPort>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new ConsultarDigitalizacionCasoDeUso(
                null!,
                intervinienteRepo,
                clienteRepo,
                documentoRepo,
                servicioCatalogos,
                conversionServicio,
                logger);
        });

        Assert.Equal("consultarVentasConClienteCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var consultarVentas = new Mock<IConsultarVentasConClienteCasoDeUso>().Object;
        var intervinienteRepo = new Mock<IIntervinienteRepositorio>().Object;
        var clienteRepo = new Mock<IClienteRepositorio>().Object;
        var documentoRepo = new Mock<IDocumentoRepositorio>().Object;
        var servicioCatalogos = new Mock<IServicioCatalogos>().Object;
        var conversionServicio = new Mock<IConversionCodigosAffinityServicio>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new ConsultarDigitalizacionCasoDeUso(
                consultarVentas,
                intervinienteRepo,
                clienteRepo,
                documentoRepo,
                servicioCatalogos,
                conversionServicio,
                null!);
        });

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConEstadosYCatalogoDevuelveVacio_DeberiaLanzarInvalidOperationException()
    {
        var consultarVentas = new Mock<IConsultarVentasConClienteCasoDeUso>().Object;
        var intervinienteRepo = new Mock<IIntervinienteRepositorio>().Object;
        var clienteRepo = new Mock<IClienteRepositorio>().Object;
        var documentoRepo = new Mock<IDocumentoRepositorio>().Object;

        var servicioCatalogos = new Mock<IServicioCatalogos>();
        servicioCatalogos
            .Setup(x => x.ObtenerValoresEstadoParaFiltroAsync("ESTADO", It.IsAny<List<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string>());

        var conversionServicio = new Mock<IConversionCodigosAffinityServicio>().Object;
        var logger = new Mock<ILoggerPort>().Object;

        var casoDeUso = new ConsultarDigitalizacionCasoDeUso(
            consultarVentas,
            intervinienteRepo,
            clienteRepo,
            documentoRepo,
            servicioCatalogos.Object,
            conversionServicio,
            logger);

        var solicitud = new ConsultarDigitalizacionSolicitud(Estados: new List<string> { "CODIGO_INEXISTENTE" });

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            casoDeUso.EjecutarAsync(solicitud, Guid.NewGuid(), 1, 10, CancellationToken.None));
    }

    [Fact]
    public async Task EjecutarAsync_SinIdentificacionTitularYSinEstados_DeberiaLlamarConsultarVentasYRetornarResultado()
    {
        var datosVentas = new List<VentaConClienteDto>();
        var respuestaRepositorio = new RespuestaConsultaRepositorio<VentaConClienteDto>
        {
            Datos = datosVentas,
            TotalRegistros = 0,
            Pagina = 1,
            TamanoPagina = 10
        };

        var consultarVentasMock = new Mock<IConsultarVentasConClienteCasoDeUso>();
        consultarVentasMock
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarVentasRequest>(), It.IsAny<Guid?>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaRepositorio);

        var intervinienteRepo = new Mock<IIntervinienteRepositorio>().Object;
        var clienteRepo = new Mock<IClienteRepositorio>().Object;
        var documentoRepo = new Mock<IDocumentoRepositorio>().Object;
        var servicioCatalogos = new Mock<IServicioCatalogos>().Object;
        var conversionServicio = new Mock<IConversionCodigosAffinityServicio>().Object;
        var logger = new Mock<ILoggerPort>().Object;

        var casoDeUso = new ConsultarDigitalizacionCasoDeUso(
            consultarVentasMock.Object,
            intervinienteRepo,
            clienteRepo,
            documentoRepo,
            servicioCatalogos,
            conversionServicio,
            logger);

        var solicitud = new ConsultarDigitalizacionSolicitud();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, Guid.NewGuid(), 1, 10, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Datos);
        Assert.Empty(resultado.Datos);
        consultarVentasMock.Verify(
            x => x.EjecutarAsync(It.IsAny<ConsultarVentasRequest>(), It.IsAny<Guid?>(), 1, 10, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Digitalizacion.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarDigitalizacionCasoDeUso"/>.
/// </summary>
public class ConsultarDigitalizacionCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IConsultarVentasConClienteCasoDeUso> _mockConsultarVentas;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IDocumentoRepositorio> _mockDocumentoRepositorio;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<IConversionCodigosAffinityServicio> _mockConversionCodigosAffinity;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ConsultarDigitalizacionCasoDeUsoPruebasUnitarias()
    {
        _mockConsultarVentas = new Mock<IConsultarVentasConClienteCasoDeUso>();
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockDocumentoRepositorio = new Mock<IDocumentoRepositorio>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockConversionCodigosAffinity = new Mock<IConversionCodigosAffinityServicio>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private static ConsultarDigitalizacionCasoDeUso CrearCasoDeUso(
        IConsultarVentasConClienteCasoDeUso? consultarVentas = null,
        IIntervinienteRepositorio? intervinienteRepositorio = null,
        IClienteRepositorio? clienteRepositorio = null,
        IDocumentoRepositorio? documentoRepositorio = null,
        IServicioCatalogos? servicioCatalogos = null,
        IConversionCodigosAffinityServicio? conversionCodigosAffinity = null,
        ILoggerPort? logger = null)
    {
        return new ConsultarDigitalizacionCasoDeUso(
            consultarVentas ?? new Mock<IConsultarVentasConClienteCasoDeUso>().Object,
            intervinienteRepositorio ?? new Mock<IIntervinienteRepositorio>().Object,
            clienteRepositorio ?? new Mock<IClienteRepositorio>().Object,
            documentoRepositorio ?? new Mock<IDocumentoRepositorio>().Object,
            servicioCatalogos ?? new Mock<IServicioCatalogos>().Object,
            conversionCodigosAffinity ?? new Mock<IConversionCodigosAffinityServicio>().Object,
            logger ?? new Mock<ILoggerPort>().Object);
    }

    /// <summary>
    /// Crea el caso de uso con un único parámetro en null para probar validación del constructor.
    /// </summary>
    private ConsultarDigitalizacionCasoDeUso CrearCasoDeUsoConParametroNull(string nombreParametroNull)
    {
        return new ConsultarDigitalizacionCasoDeUso(
            nombreParametroNull == "consultarVentasConClienteCasoDeUso" ? null! : _mockConsultarVentas.Object,
            nombreParametroNull == "intervinienteRepositorio" ? null! : _mockIntervinienteRepositorio.Object,
            nombreParametroNull == "clienteRepositorio" ? null! : _mockClienteRepositorio.Object,
            nombreParametroNull == "documentoRepositorio" ? null! : _mockDocumentoRepositorio.Object,
            nombreParametroNull == "servicioCatalogos" ? null! : _mockServicioCatalogos.Object,
            nombreParametroNull == "conversionCodigosAffinityServicio" ? null! : _mockConversionCodigosAffinity.Object,
            nombreParametroNull == "loggerEventGrid" ? null! : _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConConsultarVentasConClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUsoConParametroNull("consultarVentasConClienteCasoDeUso"));

        Assert.Equal("consultarVentasConClienteCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUsoConParametroNull("intervinienteRepositorio"));

        Assert.Equal("intervinienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUsoConParametroNull("clienteRepositorio"));

        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConDocumentoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUsoConParametroNull("documentoRepositorio"));

        Assert.Equal("documentoRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUsoConParametroNull("servicioCatalogos"));

        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConversionCodigosAffinityNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUsoConParametroNull("conversionCodigosAffinityServicio"));

        Assert.Equal("conversionCodigosAffinityServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUsoConParametroNull("loggerEventGrid"));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConSolicitudMinimaSinEstados_DeberiaDelegarEnConsultarVentasYRetornarResultado()
    {
        var solicitud = new ConsultarDigitalizacionSolicitud();
        var respuestaEsperada = RespuestaConsultaRepositorio<VentaConClienteDto>.SinPaginacion(new List<VentaConClienteDto>());

        _mockConsultarVentas
            .Setup(s => s.EjecutarAsync(It.IsAny<ConsultarVentasRequest>(), It.IsAny<Guid?>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);

        var casoDeUso = CrearCasoDeUso(consultarVentas: _mockConsultarVentas.Object);

        var resultado = await casoDeUso.EjecutarAsync(solicitud, null, null, null, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Datos);
        Assert.Empty(resultado.Datos);
        _mockConsultarVentas.Verify(
            s => s.EjecutarAsync(It.IsAny<ConsultarVentasRequest>(), null, null, null, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
