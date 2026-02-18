using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.ConexionExterna.Api.PuntosFinales.Affinity.v1;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Api.PruebasUnitarias.PuntosFinales.Affinity.v1;

/// <summary>
/// Pruebas unitarias para <see cref="AffinityControlador"/>.
/// </summary>
public class AffinityControladorPruebasUnitarias
{
    private readonly Mock<IObtenerDependientesAffinityCasoDeUso> _mockObtenerDependientesCasoDeUso;
    private readonly Mock<IObtenerPagosInstalmentosAffinityCasoDeUso> _mockObtenerPagosInstalmentosCasoDeUso;
    private readonly AffinityControlador _controlador;

    public AffinityControladorPruebasUnitarias()
    {
        _mockObtenerDependientesCasoDeUso = new Mock<IObtenerDependientesAffinityCasoDeUso>();
        _mockObtenerPagosInstalmentosCasoDeUso = new Mock<IObtenerPagosInstalmentosAffinityCasoDeUso>();

        _controlador = new AffinityControlador(
            _mockObtenerDependientesCasoDeUso.Object,
            _mockObtenerPagosInstalmentosCasoDeUso.Object);

        _controlador.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
    }

    [Fact]
    public void Constructor_ConObtenerDependientesCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AffinityControlador(
                null!,
                _mockObtenerPagosInstalmentosCasoDeUso.Object));

        Assert.Equal("obtenerDependientesCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtenerPagosInstalmentosCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AffinityControlador(
                _mockObtenerDependientesCasoDeUso.Object,
                null!));

        Assert.Equal("obtenerPagosInstalmentosCasoDeUso", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerDependientes_ConNumeroCertificadoValido_DeberiaRetornarOk()
    {
        const string numeroCertificado = "CERT-123";
        var dependientesEsperados = new List<DependienteAffinityDto>
        {
            new()
            {
                Dependent_id = 1,
                Identification = "1234567890",
                Identification_type = "C",
                Names = "Juan",
                Surnames = "Pérez"
            }
        };

        _mockObtenerDependientesCasoDeUso
            .Setup(c => c.EjecutarAsync(numeroCertificado, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dependientesEsperados);

        var resultado = await _controlador.ObtenerDependientes(numeroCertificado);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var dependientes = Assert.IsType<List<DependienteAffinityDto>>(okResult.Value);
        Assert.Single(dependientes);
        Assert.Equal(dependientesEsperados[0].Dependent_id, dependientes[0].Dependent_id);
    }

    [Fact]
    public async Task ObtenerDependientes_ConNumeroCertificadoVacio_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerDependientes("");

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequestResult.Value);
    }

    [Fact]
    public async Task ObtenerDependientes_ConNumeroCertificadoNull_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerDependientes(null!);

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequestResult.Value);
    }

    [Fact]
    public async Task ObtenerDependientes_ConListaVacia_DeberiaRetornarOkConListaVacia()
    {
        const string numeroCertificado = "CERT-123";
        _mockObtenerDependientesCasoDeUso
            .Setup(c => c.EjecutarAsync(numeroCertificado, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DependienteAffinityDto>());

        var resultado = await _controlador.ObtenerDependientes(numeroCertificado);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var dependientes = Assert.IsType<List<DependienteAffinityDto>>(okResult.Value);
        Assert.Empty(dependientes);
    }

    [Fact]
    public async Task ObtenerDependientes_ConExcepcion_DeberiaRetornarStatusCode500()
    {
        const string numeroCertificado = "CERT-123";
        _mockObtenerDependientesCasoDeUso
            .Setup(c => c.EjecutarAsync(numeroCertificado, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error interno"));

        var resultado = await _controlador.ObtenerDependientes(numeroCertificado);

        var statusCodeResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status500InternalServerError, statusCodeResult.StatusCode);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentos_ConIdContratoValido_DeberiaRetornarOk()
    {
        const string idContrato = "CONTRACT-123";
        var pagosEsperados = new PagosInstalmentosAffinityDto
        {
            Total = 1000.00m,
            TotalPaid = 500.00m,
            TotalCreditNote = 0m,
            Installments = new List<InstalmentoAffinityDto>()
        };

        _mockObtenerPagosInstalmentosCasoDeUso
            .Setup(c => c.EjecutarAsync(idContrato, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagosEsperados);

        var resultado = await _controlador.ObtenerPagosInstalmentos(idContrato);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var pagos = Assert.IsType<PagosInstalmentosAffinityDto>(okResult.Value);
        Assert.Equal(pagosEsperados.Total, pagos.Total);
        Assert.Equal(pagosEsperados.TotalPaid, pagos.TotalPaid);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentos_ConIdContratoVacio_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerPagosInstalmentos("");

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequestResult.Value);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentos_ConIdContratoNull_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerPagosInstalmentos(null!);

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequestResult.Value);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentos_ConNull_DeberiaRetornarOkConNull()
    {
        const string idContrato = "CONTRACT-123";
        _mockObtenerPagosInstalmentosCasoDeUso
            .Setup(c => c.EjecutarAsync(idContrato, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PagosInstalmentosAffinityDto?)null);

        var resultado = await _controlador.ObtenerPagosInstalmentos(idContrato);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.Null(okResult.Value);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentos_ConExcepcion_DeberiaRetornarStatusCode500()
    {
        const string idContrato = "CONTRACT-123";
        _mockObtenerPagosInstalmentosCasoDeUso
            .Setup(c => c.EjecutarAsync(idContrato, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error interno"));

        var resultado = await _controlador.ObtenerPagosInstalmentos(idContrato);

        var statusCodeResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status500InternalServerError, statusCodeResult.StatusCode);
    }
}
