using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Perfil.Api.PuntosFinales.Perfil.v1;
using SaludSa.Perfil.Core.Aplicacion.CasosDeUso;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Aplicacion.Puertos;

namespace SaludSa.Perfil.Api.PruebasUnitarias.PuntosFinales.Perfil.v1;

/// <summary>
/// Pruebas unitarias de endpoints adicionales para <see cref="PerfilControlador"/>.
/// </summary>
public class PerfilControladorEndpointsPruebasUnitarias
{
    private readonly Mock<IObtenerMenuUsuarioCasoDeUso> _mockObtenerMenuUsuarioCasoDeUso;
    private readonly Mock<IBuscarPerfilesCasoDeUso> _mockBuscarPerfilesCasoDeUso;
    private readonly Mock<IObtenerPerfilPorIdCasoDeUso> _mockObtenerPerfilPorIdCasoDeUso;
    private readonly Mock<ICrearPerfilCasoDeUso> _mockCrearPerfilCasoDeUso;
    private readonly Mock<IActualizarPerfilCasoDeUso> _mockActualizarPerfilCasoDeUso;
    private readonly Mock<ICambiarEstadoPerfilCasoDeUso> _mockCambiarEstadoPerfilCasoDeUso;
    private readonly Mock<IListarPerfilesCasoDeUso> _mockListarPerfilesCasoDeUso;
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;
    private readonly PerfilControlador _controlador;

    /// <summary>
    /// Inicializa una nueva instancia de la clase de pruebas.
    /// </summary>
    public PerfilControladorEndpointsPruebasUnitarias()
    {
        _mockObtenerMenuUsuarioCasoDeUso = new Mock<IObtenerMenuUsuarioCasoDeUso>();
        _mockBuscarPerfilesCasoDeUso = new Mock<IBuscarPerfilesCasoDeUso>();
        _mockObtenerPerfilPorIdCasoDeUso = new Mock<IObtenerPerfilPorIdCasoDeUso>();
        _mockCrearPerfilCasoDeUso = new Mock<ICrearPerfilCasoDeUso>();
        _mockActualizarPerfilCasoDeUso = new Mock<IActualizarPerfilCasoDeUso>();
        _mockCambiarEstadoPerfilCasoDeUso = new Mock<ICambiarEstadoPerfilCasoDeUso>();
        _mockListarPerfilesCasoDeUso = new Mock<IListarPerfilesCasoDeUso>();
        _mockLoggerEventGrid = new Mock<ILoggerPort>();

        var opciones = new CasosDeUsoPerfilOpciones
        {
            ObtenerMenuUsuario = _mockObtenerMenuUsuarioCasoDeUso.Object,
            BuscarPerfiles = _mockBuscarPerfilesCasoDeUso.Object,
            ObtenerPerfilPorId = _mockObtenerPerfilPorIdCasoDeUso.Object,
            CrearPerfil = _mockCrearPerfilCasoDeUso.Object,
            ActualizarPerfil = _mockActualizarPerfilCasoDeUso.Object,
            CambiarEstadoPerfil = _mockCambiarEstadoPerfilCasoDeUso.Object,
            ListarPerfiles = _mockListarPerfilesCasoDeUso.Object
        };

        _controlador = new PerfilControlador(opciones, _mockLoggerEventGrid.Object);
        _controlador.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
    }

    [Fact]
    public async Task ObtenerMiMenu_Exitoso_DeberiaRetornarOk()
    {
        var idUsuario = Guid.NewGuid();
        _controlador.ControllerContext.HttpContext.User = CrearUsuarioConClaims(idUsuario, Guid.NewGuid(), "tester");

        var respuesta = new MenuUsuarioRespuesta(idUsuario, "COD", "Perfil", new List<MenuItemDto>());
        _mockObtenerMenuUsuarioCasoDeUso
            .Setup(x => x.EjecutarAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerMiMenu(CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
    }

    [Fact]
    public async Task ObtenerMiMenu_ConTokenInvalido_DeberiaRetornarBadRequest()
    {
        _controlador.ControllerContext.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());
        var resultado = await _controlador.ObtenerMiMenu(CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task BuscarPerfiles_Exitoso_DeberiaRetornarOk()
    {
        var datos = new List<PerfilItemDto>
        {
            new(Guid.NewGuid(), "COD", "Nombre", null, true, Guid.NewGuid(), null)
        };
        var respuesta = RespuestaConsultaRepositorio<PerfilItemDto>.SinPaginacion(datos);

        _mockBuscarPerfilesCasoDeUso
            .Setup(x => x.EjecutarAsync(
                null, null, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.BuscarPerfiles(cancellationToken: CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
    }

    [Fact]
    public async Task ListarPerfiles_Exitoso_DeberiaRetornarOk()
    {
        var datos = new List<PerfilItemDto>
        {
            new(Guid.NewGuid(), "COD", "Nombre", null, true, Guid.NewGuid(), null)
        };
        var respuesta = RespuestaConsultaRepositorio<PerfilItemDto>.SinPaginacion(datos);

        _mockListarPerfilesCasoDeUso
            .Setup(x => x.EjecutarAsync(
                null, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ListarPerfiles(cancellationToken: CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
    }

    [Fact]
    public async Task ListarPerfiles_ConArgumentException_DeberiaRetornarBadRequest()
    {
        _mockListarPerfilesCasoDeUso
            .Setup(x => x.EjecutarAsync(
                It.IsAny<Guid?>(),
                It.IsAny<bool?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException("paginacion invalida"));

        var resultado = await _controlador.ListarPerfiles(cancellationToken: CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task BuscarPerfiles_ConArgumentException_DeberiaRetornarBadRequest()
    {
        _mockBuscarPerfilesCasoDeUso
            .Setup(x => x.EjecutarAsync(
                It.IsAny<Guid?>(),
                It.IsAny<string?>(),
                It.IsAny<bool?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException("filtro invalido"));

        var resultado = await _controlador.BuscarPerfiles(cancellationToken: CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task ObtenerPerfilPorId_CuandoNoExiste_DeberiaRetornarNotFound()
    {
        _mockObtenerPerfilPorIdCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new EntidadNoEncontradaException("Perfil", Guid.NewGuid()));

        var resultado = await _controlador.ObtenerPerfilPorId(Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(resultado);
    }

    [Fact]
    public async Task CrearPerfil_Exitoso_DeberiaRetornarCreatedAtAction()
    {
        _controlador.ControllerContext.HttpContext.User = CrearUsuarioConClaims(Guid.NewGuid(), Guid.NewGuid(), "auditor");
        var solicitud = new CrearPerfilSolicitud(
            "COD",
            "Perfil",
            "desc",
            null,
            true,
            new List<ComponenteUICrearDto>());
        var creado = new PerfilCreadoDto(Guid.NewGuid(), "COD", "Perfil", Guid.NewGuid(), true, 0);

        _mockCrearPerfilCasoDeUso
            .Setup(x => x.EjecutarAsync(
                solicitud,
                It.IsAny<Guid?>(),
                "auditor",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(creado);

        var resultado = await _controlador.CrearPerfil(solicitud, CancellationToken.None);

        Assert.IsType<CreatedAtActionResult>(resultado);
    }

    [Fact]
    public async Task CrearPerfil_ConEntidadYaExiste_DeberiaRetornarBadRequest()
    {
        _controlador.ControllerContext.HttpContext.User = CrearUsuarioConClaims(Guid.NewGuid(), Guid.NewGuid(), "auditor");
        var solicitud = new CrearPerfilSolicitud("COD", "Perfil", "desc", null, true, new List<ComponenteUICrearDto>());

        _mockCrearPerfilCasoDeUso
            .Setup(x => x.EjecutarAsync(
                It.IsAny<CrearPerfilSolicitud>(),
                It.IsAny<Guid?>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new EntidadYaExisteException("Perfil", "COD"));

        var resultado = await _controlador.CrearPerfil(solicitud, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task CrearPerfil_ConValidacionDominio_DeberiaRetornarBadRequest()
    {
        _controlador.ControllerContext.HttpContext.User = CrearUsuarioConClaims(Guid.NewGuid(), Guid.NewGuid(), "auditor");
        var solicitud = new CrearPerfilSolicitud("COD", "Perfil", "desc", null, true, new List<ComponenteUICrearDto>());

        _mockCrearPerfilCasoDeUso
            .Setup(x => x.EjecutarAsync(
                It.IsAny<CrearPerfilSolicitud>(),
                It.IsAny<Guid?>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ValidacionDominioException("regla"));

        var resultado = await _controlador.CrearPerfil(solicitud, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task ActualizarPerfil_ConIdRutaDistinto_DeberiaRetornarBadRequest()
    {
        var solicitud = new ActualizarPerfilSolicitud(
            Guid.NewGuid(),
            "Nombre",
            "desc",
            true,
            new List<ComponenteUICrearDto>());

        var resultado = await _controlador.ActualizarPerfil(Guid.NewGuid(), solicitud, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task ActualizarPerfil_ConEntidadNoEncontrada_DeberiaRetornarNotFound()
    {
        var idPerfil = Guid.NewGuid();
        _controlador.ControllerContext.HttpContext.User = CrearUsuarioConClaims(Guid.NewGuid(), Guid.NewGuid(), "auditor");
        var solicitud = new ActualizarPerfilSolicitud(idPerfil, "Nombre", "desc", true, new List<ComponenteUICrearDto>());

        _mockActualizarPerfilCasoDeUso
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ActualizarPerfilSolicitud>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new EntidadNoEncontradaException("Perfil", idPerfil));

        var resultado = await _controlador.ActualizarPerfil(idPerfil, solicitud, CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(resultado);
    }

    [Fact]
    public async Task ActualizarPerfil_ConEntidadYaExiste_DeberiaRetornarBadRequest()
    {
        var idPerfil = Guid.NewGuid();
        _controlador.ControllerContext.HttpContext.User = CrearUsuarioConClaims(Guid.NewGuid(), Guid.NewGuid(), "auditor");
        var solicitud = new ActualizarPerfilSolicitud(idPerfil, "Nombre", "desc", true, new List<ComponenteUICrearDto>());

        _mockActualizarPerfilCasoDeUso
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ActualizarPerfilSolicitud>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new EntidadYaExisteException("Perfil", "Nombre"));

        var resultado = await _controlador.ActualizarPerfil(idPerfil, solicitud, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task ActualizarPerfil_ConValidacionDominio_DeberiaRetornarBadRequest()
    {
        var idPerfil = Guid.NewGuid();
        _controlador.ControllerContext.HttpContext.User = CrearUsuarioConClaims(Guid.NewGuid(), Guid.NewGuid(), "auditor");
        var solicitud = new ActualizarPerfilSolicitud(idPerfil, "Nombre", "desc", true, new List<ComponenteUICrearDto>());

        _mockActualizarPerfilCasoDeUso
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ActualizarPerfilSolicitud>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ValidacionDominioException("regla"));

        var resultado = await _controlador.ActualizarPerfil(idPerfil, solicitud, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task CambiarEstadoPerfil_CuandoNoExiste_DeberiaRetornarNotFound()
    {
        var solicitud = new CambiarEstadoPerfilSolicitud(true);
        _mockCambiarEstadoPerfilCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new EntidadNoEncontradaException("Perfil", Guid.NewGuid()));

        var resultado = await _controlador.CambiarEstadoPerfil(Guid.NewGuid(), solicitud, CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(resultado);
    }

    [Fact]
    public async Task CambiarEstadoPerfil_Exitoso_DeberiaRetornarOk()
    {
        _controlador.ControllerContext.HttpContext.User = CrearUsuarioConClaims(Guid.NewGuid(), Guid.NewGuid(), "auditor");
        var idPerfil = Guid.NewGuid();
        var solicitud = new CambiarEstadoPerfilSolicitud(false);
        var respuesta = new PerfilEstadoCambiadoDto(idPerfil, "COD", "Perfil", Guid.NewGuid(), false);

        _mockCambiarEstadoPerfilCasoDeUso
            .Setup(x => x.EjecutarAsync(idPerfil, false, "auditor", It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.CambiarEstadoPerfil(idPerfil, solicitud, CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
    }

    private static ClaimsPrincipal CrearUsuarioConClaims(Guid idUsuario, Guid idCompania, string nombre)
    {
        var identidad = new ClaimsIdentity(
            new[]
            {
                new Claim("sub", idUsuario.ToString()),
                new Claim("id_compania", idCompania.ToString()),
                new Claim(ClaimTypes.Name, nombre)
            },
            "TestAuth");

        return new ClaimsPrincipal(identidad);
    }
}
