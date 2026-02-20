using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarDatosClientePorSponsorCasoDeUso.
/// </summary>
public class ConsultarDatosClientePorSponsorCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _mockVentaRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<IContactoRepositorio> _mockContactoRepositorio;
    private readonly Mock<IServicioCompania> _mockServicioCompania;
    private readonly ConsultarDatosClientePorSponsorCasoDeUso _casoDeUso;

    public ConsultarDatosClientePorSponsorCasoDeUsoPruebasUnitarias()
    {
        _mockVentaRepositorio = new Mock<IVentaRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockContactoRepositorio = new Mock<IContactoRepositorio>();
        _mockServicioCompania = new Mock<IServicioCompania>();
        _casoDeUso = new ConsultarDatosClientePorSponsorCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockContactoRepositorio.Object,
            _mockServicioCompania.Object);
    }

    [Fact]
    public void Constructor_ConVentaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDatosClientePorSponsorCasoDeUso(
                null!,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                _mockServicioCompania.Object));
        Assert.Equal("ventaRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDatosClientePorSponsorCasoDeUso(
                _mockVentaRepositorio.Object,
                null!,
                _mockIntervinienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                _mockServicioCompania.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDatosClientePorSponsorCasoDeUso(
                _mockVentaRepositorio.Object,
                _mockClienteRepositorio.Object,
                null!,
                _mockContactoRepositorio.Object,
                _mockServicioCompania.Object));
        Assert.Equal("intervinienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConContactoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDatosClientePorSponsorCasoDeUso(
                _mockVentaRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                null!,
                _mockServicioCompania.Object));
        Assert.Equal("contactoRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioCompaniaNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDatosClientePorSponsorCasoDeUso(
                _mockVentaRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                null!));
        Assert.Equal("servicioCompania", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConNumeroIdentificacionNoExistente_DeberiaRetornarListaVacia()
    {
        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "9999999999",
            IdSponsor = null
        };

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Interviniente?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.ClientesPorSponsor);
    }

    [Fact]
    public async Task EjecutarAsync_SinFiltros_DeberiaConsultarTodosIntervinientes()
    {
        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = null,
            IdSponsor = null
        };

        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente>());

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.ClientesPorSponsor);
    }
}
