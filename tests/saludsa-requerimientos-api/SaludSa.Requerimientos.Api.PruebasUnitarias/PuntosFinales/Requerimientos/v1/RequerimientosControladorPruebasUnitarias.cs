using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Requerimientos.Api.PuntosFinales.Requerimientos.v1;
using SaludSa.Requerimientos.Core.Aplicacion.CasosDeUso;
using SaludSa.Requerimientos.Core.Aplicacion.Contratos;
using SaludSa.Requerimientos.Core.Dominio.Entidades;
using SaludSa.Requerimientos.Core.Puertos;

namespace SaludSa.Requerimientos.Api.PruebasUnitarias.PuntosFinales.Requerimientos.v1;

/// <summary>
/// Pruebas unitarias para <see cref="RequerimientosControlador"/>.
/// Usa instancias reales de los casos de uso con dependencias mockeadas (Moq no puede mockear métodos no virtuales de clases concretas).
/// </summary>
public class RequerimientosControladorPruebasUnitarias
{
    private readonly Mock<IObtencionDatosEmpresaServicio> _mockObtencionGenerar;
    private readonly Mock<IConexionExternaGrpcClient> _mockConexionGenerar;
    private readonly Mock<IRepositorioSolicitud> _mockRepoConsultar;
    private readonly Mock<ILoggerPort> _mockLoggerConsultar;
    private readonly Mock<IObtencionDatosEmpresaServicio> _mockObtencionProductos;
    private readonly Mock<IConexionExternaGrpcClient> _mockConexionProductos;
    private readonly Mock<ILoggerPort> _mockLoggerController;
    private readonly RequerimientosControlador _controlador;

    public RequerimientosControladorPruebasUnitarias()
    {
        _mockObtencionGenerar = new Mock<IObtencionDatosEmpresaServicio>();
        _mockConexionGenerar = new Mock<IConexionExternaGrpcClient>();
        _mockRepoConsultar = new Mock<IRepositorioSolicitud>();
        _mockLoggerConsultar = new Mock<ILoggerPort>();
        _mockObtencionProductos = new Mock<IObtencionDatosEmpresaServicio>();
        _mockConexionProductos = new Mock<IConexionExternaGrpcClient>();
        _mockLoggerController = new Mock<ILoggerPort>();

        var generarCasoDeUso = new GenerarRequerimientoCasoDeUso(
            _mockObtencionGenerar.Object,
            _mockConexionGenerar.Object);
        var consultarCasoDeUso = new ConsultarRequerimientosCasoDeUso(
            _mockRepoConsultar.Object,
            _mockLoggerConsultar.Object);
        var obtenerProductosCasoDeUso = new ObtenerProductosRequerimientoCasoDeUso(
            _mockObtencionProductos.Object,
            _mockConexionProductos.Object);

        _controlador = new RequerimientosControlador(
            generarCasoDeUso,
            consultarCasoDeUso,
            obtenerProductosCasoDeUso,
            _mockLoggerController.Object);
        EstablecerUsuarioConIdCompania(Guid.NewGuid());
    }

    private void EstablecerUsuarioConIdCompania(Guid idCompania)
    {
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

    private void EstablecerUsuarioSinIdCompania()
    {
        var claims = new List<Claim> { new Claim("sub", Guid.NewGuid().ToString()) };
        _controlador.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")) }
        };
    }

    #region Constructor

    [Fact]
    public void Constructor_ConGenerarRequerimientoNull_DeberiaLanzarArgumentNullException()
    {
        var consultar = new ConsultarRequerimientosCasoDeUso(Mock.Of<IRepositorioSolicitud>(), Mock.Of<ILoggerPort>());
        var obtenerProductos = new ObtenerProductosRequerimientoCasoDeUso(
            Mock.Of<IObtencionDatosEmpresaServicio>(),
            Mock.Of<IConexionExternaGrpcClient>());
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RequerimientosControlador(
                null!,
                consultar,
                obtenerProductos,
                _mockLoggerController.Object));
        Assert.Equal("generarRequerimientoCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarRequerimientosNull_DeberiaLanzarArgumentNullException()
    {
        var generar = new GenerarRequerimientoCasoDeUso(
            Mock.Of<IObtencionDatosEmpresaServicio>(),
            Mock.Of<IConexionExternaGrpcClient>());
        var obtenerProductos = new ObtenerProductosRequerimientoCasoDeUso(
            Mock.Of<IObtencionDatosEmpresaServicio>(),
            Mock.Of<IConexionExternaGrpcClient>());
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RequerimientosControlador(
                generar,
                null!,
                obtenerProductos,
                _mockLoggerController.Object));
        Assert.Equal("consultarRequerimientosCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtenerProductosNull_DeberiaLanzarArgumentNullException()
    {
        var generar = new GenerarRequerimientoCasoDeUso(
            Mock.Of<IObtencionDatosEmpresaServicio>(),
            Mock.Of<IConexionExternaGrpcClient>());
        var consultar = new ConsultarRequerimientosCasoDeUso(Mock.Of<IRepositorioSolicitud>(), Mock.Of<ILoggerPort>());
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RequerimientosControlador(
                generar,
                consultar,
                null!,
                _mockLoggerController.Object));
        Assert.Equal("obtenerProductosRequerimientoCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var generar = new GenerarRequerimientoCasoDeUso(
            Mock.Of<IObtencionDatosEmpresaServicio>(),
            Mock.Of<IConexionExternaGrpcClient>());
        var consultar = new ConsultarRequerimientosCasoDeUso(Mock.Of<IRepositorioSolicitud>(), Mock.Of<ILoggerPort>());
        var obtenerProductos = new ObtenerProductosRequerimientoCasoDeUso(
            Mock.Of<IObtencionDatosEmpresaServicio>(),
            Mock.Of<IConexionExternaGrpcClient>());
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RequerimientosControlador(generar, consultar, obtenerProductos, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region CrearRequerimiento

    [Fact]
    public async Task CrearRequerimiento_SinIdTenant_DeberiaRetornar401()
    {
        EstablecerUsuarioSinIdCompania();
        var solicitud = CrearRequerimientoSolicitudValida();

        var resultado = await _controlador.CrearRequerimiento(solicitud);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(401, objectResult.StatusCode);
        _mockConexionGenerar.Verify(
            x => x.GenerarRequerimientoAsync(It.IsAny<GenerarRequerimientoRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CrearRequerimiento_Exito_DeberiaRetornar200()
    {
        var idTenant = Guid.NewGuid();
        EstablecerUsuarioConIdCompania(idTenant);
        var solicitud = CrearRequerimientoSolicitudValida();
        _mockObtencionGenerar
            .Setup(x => x.ObtenerIdAffinityAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _mockConexionGenerar
            .Setup(x => x.GenerarRequerimientoAsync(It.IsAny<GenerarRequerimientoRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GenerarRequerimientoResponse
            {
                Exito = true,
                Requerimiento = new GenerarRequerimientoDto { RequirementFlowEventId = 123 }
            });

        var resultado = await _controlador.CrearRequerimiento(solicitud);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<RequerimientoGeneradoDto>>(okResult.Value);
        Assert.Equal(200, respuesta.Resultado.Codigo);
        Assert.NotNull(respuesta.Data);
        Assert.Equal(123, respuesta.Data!.RequirementFlowEventId);
    }

    [Fact]
    public async Task CrearRequerimiento_ValidacionDominioException_DeberiaRetornar400()
    {
        EstablecerUsuarioConIdCompania(Guid.NewGuid());
        var solicitud = CrearRequerimientoSolicitudValida();
        _mockObtencionGenerar
            .Setup(x => x.ObtenerIdAffinityAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _mockConexionGenerar
            .Setup(x => x.GenerarRequerimientoAsync(It.IsAny<GenerarRequerimientoRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GenerarRequerimientoResponse { Exito = false, Mensaje = "Error validación" });

        var resultado = await _controlador.CrearRequerimiento(solicitud);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
    }

    [Fact]
    public async Task CrearRequerimiento_UnauthorizedAccessException_DeberiaRetornar401()
    {
        EstablecerUsuarioConIdCompania(Guid.NewGuid());
        var solicitud = CrearRequerimientoSolicitudValida();
        _mockObtencionGenerar
            .Setup(x => x.ObtenerIdAffinityAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("No autorizado"));

        var resultado = await _controlador.CrearRequerimiento(solicitud);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(401, objectResult.StatusCode);
    }

    [Fact]
    public async Task CrearRequerimiento_ExcepcionGeneral_DeberiaRetornar500()
    {
        EstablecerUsuarioConIdCompania(Guid.NewGuid());
        var solicitud = CrearRequerimientoSolicitudValida();
        _mockObtencionGenerar
            .Setup(x => x.ObtenerIdAffinityAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error inesperado"));

        var resultado = await _controlador.CrearRequerimiento(solicitud);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
    }

    #endregion

    #region ConsultarRequerimientos

    [Fact]
    public async Task ConsultarRequerimientos_Exito_DeberiaRetornar200()
    {
        var request = new ConsultarRequerimientosRequest();
        _mockRepoConsultar
            .Setup(x => x.ConsultarRequerimientosSinPaginacionAsync(It.IsAny<ConsultarRequerimientosRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Solicitud>());

        var resultado = await _controlador.ConsultarRequerimientos(request);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(okResult.Value);
    }

    [Fact]
    public async Task ConsultarRequerimientos_UnauthorizedAccessException_DeberiaRetornar500()
    {
        var request = new ConsultarRequerimientosRequest();
        _mockRepoConsultar
            .Setup(x => x.ConsultarRequerimientosSinPaginacionAsync(It.IsAny<ConsultarRequerimientosRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("No autorizado"));

        var resultado = await _controlador.ConsultarRequerimientos(request);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
    }

    [Fact]
    public async Task ConsultarRequerimientos_ExcepcionGeneral_DeberiaRetornar500()
    {
        var request = new ConsultarRequerimientosRequest();
        _mockRepoConsultar
            .Setup(x => x.ConsultarRequerimientosSinPaginacionAsync(It.IsAny<ConsultarRequerimientosRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error inesperado"));

        var resultado = await _controlador.ConsultarRequerimientos(request);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
    }

    #endregion

    #region ObtenerProductosRequerimiento

    [Fact]
    public async Task ObtenerProductosRequerimiento_SinIdTenant_DeberiaRetornar401()
    {
        EstablecerUsuarioSinIdCompania();

        var resultado = await _controlador.ObtenerProductosRequerimiento("1234567890");

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(401, objectResult.StatusCode);
        _mockConexionProductos.Verify(
            x => x.ObtenerProductosRequerimientoAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerProductosRequerimiento_IdentificacionVacia_DeberiaRetornar400()
    {
        EstablecerUsuarioConIdCompania(Guid.NewGuid());

        var resultado = await _controlador.ObtenerProductosRequerimiento("   ");

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
    }

    [Fact]
    public async Task ObtenerProductosRequerimiento_Exito_DeberiaRetornar200()
    {
        var idTenant = Guid.NewGuid();
        EstablecerUsuarioConIdCompania(idTenant);
        _mockObtencionProductos
            .Setup(x => x.ObtenerIdAffinityAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        var responseProductos = new ObtenerProductosRequerimientoResponse { Exito = true };
        responseProductos.Productos.Add(new ProductoRequerimientoDto
        {
            ProductId = 1,
            ProductName = "Producto A",
            ProductGroupId = 10,
            ProductGroupName = "Grupo A",
            PlanId = 5,
            PlanName = "Plan A",
            ClientId = 1,
            StartDate = "2025-01-01",
            EndDate = "2025-12-31",
            ContractId = 100,
            CertificateNumber = "CERT-001",
            StateContractName = "Activo"
        });
        _mockConexionProductos
            .Setup(x => x.ObtenerProductosRequerimientoAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(responseProductos);

        var resultado = await _controlador.ObtenerProductosRequerimiento("1306753698");

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<List<ProductoRequerimientoItemDto>>>(okResult.Value);
        Assert.Equal(200, respuesta.Resultado.Codigo);
        Assert.NotNull(respuesta.Data);
        Assert.Single(respuesta.Data!);
    }

    [Fact]
    public async Task ObtenerProductosRequerimiento_UnauthorizedAccessException_DeberiaRetornar401()
    {
        EstablecerUsuarioConIdCompania(Guid.NewGuid());
        _mockObtencionProductos
            .Setup(x => x.ObtenerIdAffinityAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("No autorizado"));

        var resultado = await _controlador.ObtenerProductosRequerimiento("1306753698");

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(401, objectResult.StatusCode);
    }

    [Fact]
    public async Task ObtenerProductosRequerimiento_ValidacionDominioException_DeberiaRetornar400()
    {
        EstablecerUsuarioConIdCompania(Guid.NewGuid());
        _mockObtencionProductos
            .Setup(x => x.ObtenerIdAffinityAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _mockConexionProductos
            .Setup(x => x.ObtenerProductosRequerimientoAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ObtenerProductosRequerimientoResponse { Exito = false, Mensaje = "Error validación" });

        var resultado = await _controlador.ObtenerProductosRequerimiento("1306753698");

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
    }

    [Fact]
    public async Task ObtenerProductosRequerimiento_ExcepcionGeneral_DeberiaRetornar500()
    {
        EstablecerUsuarioConIdCompania(Guid.NewGuid());
        _mockObtencionProductos
            .Setup(x => x.ObtenerIdAffinityAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error inesperado"));

        var resultado = await _controlador.ObtenerProductosRequerimiento("1306753698");

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
    }

    #endregion

    private static CrearRequerimientoSolicitud CrearRequerimientoSolicitudValida()
    {
        return new CrearRequerimientoSolicitud(
            IdCliente: 1,
            Identificacion: "1306753698",
            IdCatTipoSolicitud: 1,
            IdCatTipoSolicitante: 1,
            ContractId: 100,
            NombreSolicitante: "Juan Perez",
            RelacionConTitular: "Titular",
            Observacion: null,
            TelefonosContacto: new List<TelefonoContactoDto> { new("CEL", "593", "999999999", true) });
    }
}
