using Moq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Api.PuntosFinales.Compania.v1;

namespace SaludSa.Usuarios.Api.PruebasUnitarias.PuntosFinales.Compania.v1;

/// <summary>
/// Pruebas unitarias para CompaniaControlador.
/// </summary>
public class CompaniaControladorPruebasUnitarias
{
    private readonly Mock<IObtenerJerarquiaCompaniasCasoDeUso> _mockObtenerJerarquiaCompanias;
    private readonly Mock<IObtenerNegociosPorRolCasoDeUso> _mockObtenerNegociosPorRol;
    private readonly Mock<IObtenerNegociosCasoDeUso> _mockObtenerNegocios;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly CompaniaControlador _controlador;

    public CompaniaControladorPruebasUnitarias()
    {
        _mockObtenerJerarquiaCompanias = new Mock<IObtenerJerarquiaCompaniasCasoDeUso>();
        _mockObtenerNegociosPorRol = new Mock<IObtenerNegociosPorRolCasoDeUso>();
        _mockObtenerNegocios = new Mock<IObtenerNegociosCasoDeUso>();
        _mockLogger = new Mock<ILoggerPort>();
        _controlador = new CompaniaControlador(
            _mockObtenerJerarquiaCompanias.Object,
            _mockObtenerNegociosPorRol.Object,
            _mockObtenerNegocios.Object,
            _mockLogger.Object);
        var idCompania = Guid.NewGuid();
        var claims = new List<Claim>
        {
            new Claim("sub", Guid.NewGuid().ToString()),
            new Claim("id_compania", idCompania.ToString())
        };
        _controlador.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")) }
        };
    }

    [Fact]
    public async Task ObtenerJerarquia_Exitoso_DeberiaRetornarOk()
    {
        var idTenant = Guid.Parse(_controlador.ControllerContext.HttpContext!.User.FindFirst("id_compania")!.Value);
        var resultado = new List<CompaniaItemDto>
        {
            new CompaniaItemDto(Guid.NewGuid(), "COD", "Razon Social")
        };
        _mockObtenerJerarquiaCompanias
            .Setup(c => c.EjecutarAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(resultado);

        var respuesta = await _controlador.ObtenerJerarquia(default);

        var okResult = Assert.IsType<OkObjectResult>(respuesta);
        var respuestaApi = Assert.IsType<SaludSa.Compartido.Aplicacion.Contratos.RespuestaApi<List<CompaniaItemDto>>>(okResult.Value);
        Assert.Equal(200, respuestaApi.Resultado.Codigo);
        Assert.Single(respuestaApi.Data!);
    }

    [Fact]
    public async Task ObtenerJerarquia_SinIdCompaniaEnToken_DeberiaRetornarBadRequest()
    {
        var controladorSinCompania = new CompaniaControlador(
            _mockObtenerJerarquiaCompanias.Object,
            _mockObtenerNegociosPorRol.Object,
            _mockObtenerNegocios.Object,
            _mockLogger.Object);
        controladorSinCompania.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(new List<Claim> { new Claim("sub", Guid.NewGuid().ToString()) }, "Test")) }
        };

        var resultado = await controladorSinCompania.ObtenerJerarquia(default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task ObtenerNegociosPorRol_IdCodigoRolVacio_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerNegociosPorRol(Guid.Empty, 1, 10, null, default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task ObtenerNegocios_Exitoso_DeberiaRetornarOk()
    {
        var idTenant = Guid.Parse(_controlador.ControllerContext.HttpContext!.User.FindFirst("id_compania")!.Value);
        var resultado = new List<CompaniaNegocioConCompaniaDto>();
        _mockObtenerNegocios
            .Setup(c => c.EjecutarAsync(idTenant, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(resultado);

        var respuesta = await _controlador.ObtenerNegocios(null, null, default);

        var okResult = Assert.IsType<OkObjectResult>(respuesta);
        var respuestaApi = Assert.IsType<SaludSa.Compartido.Aplicacion.Contratos.RespuestaApi<List<CompaniaNegocioConCompaniaDto>>>(okResult.Value);
        Assert.Equal(200, respuestaApi.Resultado.Codigo);
    }

    [Fact]
    public async Task ObtenerNegociosPorRol_Exitoso_DeberiaRetornarOk()
    {
        var idCodigoRol = Guid.NewGuid();
        var idTenant = Guid.Parse(_controlador.ControllerContext.HttpContext!.User.FindFirst("id_compania")!.Value);
        var respuesta = new NegociosPorRolPaginadosRespuesta(
            Negocios: new List<CompaniaNegocioConCompaniaDto>(),
            TotalRegistros: 0,
            NumeroPagina: 1,
            TamanoPagina: 10,
            TotalPaginas: 0);
        _mockObtenerNegociosPorRol
            .Setup(c => c.EjecutarAsync(idTenant, It.IsAny<ListarNegociosPorRolSolicitud>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerNegociosPorRol(idCodigoRol, 1, 10, null, default);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuestaApi = Assert.IsType<SaludSa.Compartido.Aplicacion.Contratos.RespuestaApi<NegociosPorRolPaginadosRespuesta>>(okResult.Value);
        Assert.Equal(200, respuestaApi.Resultado.Codigo);
    }

    [Fact]
    public async Task ObtenerJerarquia_ConExcepcionArgument_DeberiaRetornarBadRequest()
    {
        var idTenant = Guid.Parse(_controlador.ControllerContext.HttpContext!.User.FindFirst("id_compania")!.Value);
        _mockObtenerJerarquiaCompanias
            .Setup(c => c.EjecutarAsync(idTenant, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException("Id inválido"));

        var resultado = await _controlador.ObtenerJerarquia(default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task ObtenerJerarquia_ConEntidadNoEncontrada_DeberiaRetornarNotFound()
    {
        var idTenant = Guid.Parse(_controlador.ControllerContext.HttpContext!.User.FindFirst("id_compania")!.Value);
        _mockObtenerJerarquiaCompanias
            .Setup(c => c.EjecutarAsync(idTenant, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new EntidadNoEncontradaException("CompaniaNegocio", idTenant));

        var resultado = await _controlador.ObtenerJerarquia(default);

        var notFound = Assert.IsType<NotFoundObjectResult>(resultado);
        Assert.NotNull(notFound.Value);
    }

    [Fact]
    public async Task ObtenerJerarquia_ConValidacionDominio_DeberiaRetornarBadRequest()
    {
        var idTenant = Guid.Parse(_controlador.ControllerContext.HttpContext!.User.FindFirst("id_compania")!.Value);
        _mockObtenerJerarquiaCompanias
            .Setup(c => c.EjecutarAsync(idTenant, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ValidacionDominioException("Validación fallida"));

        var resultado = await _controlador.ObtenerJerarquia(default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task ObtenerNegocios_ConExcepcion_DeberiaRetornarError()
    {
        var idTenant = Guid.Parse(_controlador.ControllerContext.HttpContext!.User.FindFirst("id_compania")!.Value);
        _mockObtenerNegocios
            .Setup(c => c.EjecutarAsync(idTenant, null, null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error inesperado"));

        var resultado = await _controlador.ObtenerNegocios(null, null, default);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.True(objectResult.StatusCode >= 400);
    }
}
