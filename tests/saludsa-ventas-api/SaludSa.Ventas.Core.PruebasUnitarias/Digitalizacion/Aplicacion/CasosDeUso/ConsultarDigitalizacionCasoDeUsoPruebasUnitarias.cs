using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;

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
    private readonly Mock<IConversionCodigosAffinityServicio> _mockConversionAffinity;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ConsultarDigitalizacionCasoDeUsoPruebasUnitarias()
    {
        _mockConsultarVentas = new Mock<IConsultarVentasConClienteCasoDeUso>();
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockDocumentoRepositorio = new Mock<IDocumentoRepositorio>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockConversionAffinity = new Mock<IConversionCodigosAffinityServicio>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private static ConsultarDigitalizacionCasoDeUso CrearCasoDeUso(
        IConsultarVentasConClienteCasoDeUso consultarVentas,
        IIntervinienteRepositorio intervinienteRepositorio,
        IClienteRepositorio clienteRepositorio,
        IDocumentoRepositorio documentoRepositorio,
        IServicioCatalogos servicioCatalogos,
        IConversionCodigosAffinityServicio conversionAffinity,
        ILoggerPort logger)
    {
        return new ConsultarDigitalizacionCasoDeUso(
            consultarVentas,
            intervinienteRepositorio,
            clienteRepositorio,
            documentoRepositorio,
            servicioCatalogos,
            conversionAffinity,
            logger);
    }

    [Fact]
    public void Constructor_ConConsultarVentasNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                null!,
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockDocumentoRepositorio.Object,
                _mockServicioCatalogos.Object,
                _mockConversionAffinity.Object,
                _mockLogger.Object));
        Assert.Equal("consultarVentasConClienteCasoDeUso", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConSolicitudMinimaSinFiltros_DeberiaDevolverResultadoDelRepositorio()
    {
        var solicitud = new ConsultarDigitalizacionSolicitud();
        var respuestaVentas = new RespuestaConsultaRepositorio<VentaConClienteDto>
        {
            Datos = [],
            TotalRegistros = 0
        };
        _mockConsultarVentas
            .Setup(s => s.EjecutarAsync(It.IsAny<SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.ConsultarVentasRequest>(), It.IsAny<Guid?>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaVentas);

        var casoDeUso = CrearCasoDeUso(
            _mockConsultarVentas.Object,
            _mockIntervinienteRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockDocumentoRepositorio.Object,
            _mockServicioCatalogos.Object,
            _mockConversionAffinity.Object,
            _mockLogger.Object);

        var resultado = await casoDeUso.EjecutarAsync(solicitud, null, null, null, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Datos);
        Assert.Empty(resultado.Datos);
    }
}
