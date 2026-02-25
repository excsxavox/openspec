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
