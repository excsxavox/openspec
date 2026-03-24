using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Xunit;
using ClienteEntidad = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
using Venta = SaludSa.Ventas.Core.Certificado.Entidades.Venta;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarSponsorsPorClienteCasoDeUso"/>.
/// </summary>
public class ConsultarSponsorsPorClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<IVentaRepositorio> _mockVentaRepositorio;
    private readonly Mock<IServicioCompania> _mockServicioCompania;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ConsultarSponsorsPorClienteCasoDeUsoPruebasUnitarias()
    {
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockVentaRepositorio = new Mock<IVentaRepositorio>();
        _mockServicioCompania = new Mock<IServicioCompania>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private static ConsultarSponsorsPorClienteCasoDeUso CrearCasoDeUso(
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        IVentaRepositorio ventaRepositorio,
        IServicioCompania servicioCompania,
        ILoggerPort logger) =>
        new ConsultarSponsorsPorClienteCasoDeUso(
            clienteRepositorio,
            intervinienteRepositorio,
            ventaRepositorio,
            servicioCompania,
            logger);

    #region Constructor

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(null!, _mockIntervinienteRepositorio.Object, _mockVentaRepositorio.Object, _mockServicioCompania.Object, _mockLogger.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(_mockClienteRepositorio.Object, _mockIntervinienteRepositorio.Object, _mockVentaRepositorio.Object, _mockServicioCompania.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    #endregion

    #region EjecutarAsync

    [Fact]
    public async Task EjecutarAsync_SinIdClienteNiNumeroIdentificacion_DeberiaRetornarListaVacia()
    {
        var casoDeUso = CrearCasoDeUso(
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockVentaRepositorio.Object,
            _mockServicioCompania.Object,
            _mockLogger.Object);

        var result = await casoDeUso.EjecutarAsync(new ConsultarSponsorsPorClienteRequest(), CancellationToken.None);

        Assert.NotNull(result);
        Assert.NotNull(result.Sponsors);
        Assert.Empty(result.Sponsors);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCliente_DeberiaConsultarVentasYDevolverSponsors()
    {
        var idCliente = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var venta = new Venta { IdCompania = idCompania, IdClienteTipoTitular = idCliente, IdClienteTipoContratante = Guid.NewGuid() };
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdsConIntervinienteAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ClienteEntidad>());
        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta> { venta });
        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Compañía Test"));

        var casoDeUso = CrearCasoDeUso(
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockVentaRepositorio.Object,
            _mockServicioCompania.Object,
            _mockLogger.Object);

        var result = await casoDeUso.EjecutarAsync(new ConsultarSponsorsPorClienteRequest { IdCliente = idCliente }, CancellationToken.None);

        Assert.NotNull(result.Sponsors);
        Assert.Single(result.Sponsors);
        Assert.Equal(idCompania.ToString(), result.Sponsors[0].Id);
        Assert.Equal("Compañía Test", result.Sponsors[0].Nombre);
    }

    [Fact]
    public async Task EjecutarAsync_ConNumeroIdentificacionSinIntervinientes_DeberiaRetornarListaVacia()
    {
        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarIntervinientesFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Interviniente>());

        var casoDeUso = CrearCasoDeUso(
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockVentaRepositorio.Object,
            _mockServicioCompania.Object,
            _mockLogger.Object);

        var result = await casoDeUso.EjecutarAsync(new ConsultarSponsorsPorClienteRequest { NumeroIdentificacion = "1234567890" }, CancellationToken.None);

        Assert.NotNull(result.Sponsors);
        Assert.Empty(result.Sponsors);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoObtenerNombreCompaniaLanzaExcepcion_DeberiaUsarNombreFallback()
    {
        var idCliente = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var venta = new Venta { IdCompania = idCompania, IdClienteTipoTitular = idCliente, IdClienteTipoContratante = Guid.NewGuid() };
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdsConIntervinienteAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ClienteEntidad>());
        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta> { venta });
        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error servicio"));

        var casoDeUso = CrearCasoDeUso(
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockVentaRepositorio.Object,
            _mockServicioCompania.Object,
            _mockLogger.Object);

        var result = await casoDeUso.EjecutarAsync(new ConsultarSponsorsPorClienteRequest { IdCliente = idCliente }, CancellationToken.None);

        Assert.NotNull(result.Sponsors);
        Assert.Single(result.Sponsors);
        Assert.StartsWith("Sponsor ", result.Sponsors[0].Nombre);
        Assert.True(result.Sponsors[0].Nombre.Length > 8);
    }

    /// <summary>
    /// Si el cliente es titular y contratante en la misma venta, debe contar solo como titular (sin doble conteo).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_MismaVentaTitularYContratante_DeberiaContarSoloComoTitular()
    {
        var idCliente = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var venta = new Venta
        {
            IdCompania = idCompania,
            IdClienteTipoTitular = idCliente,
            IdClienteTipoContratante = idCliente
        };
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdsConIntervinienteAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ClienteEntidad>());
        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta> { venta });
        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Compañía Test"));

        var casoDeUso = CrearCasoDeUso(
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockVentaRepositorio.Object,
            _mockServicioCompania.Object,
            _mockLogger.Object);

        var result = await casoDeUso.EjecutarAsync(new ConsultarSponsorsPorClienteRequest { IdCliente = idCliente }, CancellationToken.None);

        Assert.NotNull(result.Sponsors);
        Assert.Single(result.Sponsors);
        Assert.Equal(1, result.Sponsors[0].Titular);
        Assert.Equal(0, result.Sponsors[0].Contratante);
        Assert.Equal(1, result.Sponsors[0].Total);
    }

    #endregion
}
