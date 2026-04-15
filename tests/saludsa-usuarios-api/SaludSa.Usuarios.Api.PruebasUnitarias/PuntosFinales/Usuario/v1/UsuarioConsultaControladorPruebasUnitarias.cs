using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using Entidades = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Api.PruebasUnitarias.PuntosFinales.Usuario.v1;

/// <summary>
/// Pruebas unitarias para <see cref="UsuarioConsultaControlador"/> (listar, obtener por id, jerarquía, perfil y lugares).
/// </summary>
public class UsuarioConsultaControladorPruebasUnitarias
{
    private readonly Mock<IUsuarioRepositorio> _mockUsuarioRepositorio = new();
    private readonly Mock<IServicioPerfilUsuario> _mockServicioPerfilUsuario = new();
    private readonly ListarUsuariosCasoDeUso _listarUsuariosCasoDeUso;
    private readonly Mock<IObtenerUsuarioCasoDeUso> _mockObtenerUsuario = new();
    private readonly Mock<IObtenerUsuariosPorLugaresCasoDeUso> _mockObtenerPorLugares = new();
    private readonly Mock<IObtenerUsuariosPorPerfilYLugaresCasoDeUso> _mockObtenerPorPerfilYLugares = new();
    private readonly Mock<IObtenerLugarPorIdAffinityCasoDeUso> _mockObtenerLugarPorAffinity = new();
    private readonly Mock<ILoggerPort> _mockLogger = new();
    private readonly Mock<IAuditoriaPort> _mockAuditoria = new();

    public UsuarioConsultaControladorPruebasUnitarias()
    {
        _listarUsuariosCasoDeUso = new ListarUsuariosCasoDeUso(
            _mockUsuarioRepositorio.Object,
            _mockServicioPerfilUsuario.Object);
    }

    private UsuarioConsultaControlador CrearControlador()
    {
        return new UsuarioConsultaControlador(
            _listarUsuariosCasoDeUso,
            _mockObtenerUsuario.Object,
            _mockObtenerPorLugares.Object,
            _mockObtenerPorPerfilYLugares.Object,
            _mockObtenerLugarPorAffinity.Object,
            _mockLogger.Object,
            _mockAuditoria.Object);
    }

    private static void ConfigurarUsuarioConSub(UsuarioConsultaControlador controlador, Guid? idUsuario = null)
    {
        var sub = idUsuario ?? Guid.NewGuid();
        var identity = new ClaimsIdentity(
            new[] { new Claim("sub", sub.ToString()) },
            "TestAuthType");
        controlador.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
    }

    private static UsuarioRespuesta CrearUsuarioRespuestaPrueba(Guid idUsuario)
    {
        var idCompania = Guid.NewGuid();
        return new UsuarioRespuesta(
            IdUsuario: idUsuario,
            Correo: "test@test.com",
            Nombre: "Nombre",
            Apellido: "Apellido",
            NombreCompleto: "Nombre Apellido",
            NombreUsuario: "test@test.com",
            Identificacion: "123",
            Tipo: Entidades.TipoUsuario.Interno,
            TipoDescripcion: "Interno",
            IdCompania: idCompania,
            IdPerfil: null,
            Activo: true,
            FechaCreacion: DateTime.UtcNow,
            FechaModificacion: null,
            ZonaJerarquia: null,
            Lugares: new List<LugarJerarquiaDto>(),
            TipoIdentificacion: null,
            CodigoIdentificacion: null,
            IdAffinity: null);
    }

    [Fact]
    public async Task Listar_PageMenorQueUno_RetornaBadRequest()
    {
        var controlador = CrearControlador();
        var solicitud = new ListarUsuariosSolicitud(Guid.NewGuid(), Page: 0, PageSize: 10);

        var resultado = await controlador.Listar(solicitud, perfil: null, default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        var api = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, api.Resultado.Codigo);
    }

    [Fact]
    public async Task Listar_PageSizeCero_RetornaBadRequest()
    {
        var controlador = CrearControlador();
        var solicitud = new ListarUsuariosSolicitud(Guid.NewGuid(), Page: 1, PageSize: 0);

        var resultado = await controlador.Listar(solicitud, perfil: null, default);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task Listar_PageSizeMayorQueCien_RetornaBadRequest()
    {
        var controlador = CrearControlador();
        var solicitud = new ListarUsuariosSolicitud(Guid.NewGuid(), Page: 1, PageSize: 101);

        var resultado = await controlador.Listar(solicitud, perfil: null, default);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task Listar_IdCompaniaVacio_RetornaBadRequest()
    {
        var controlador = CrearControlador();
        var solicitud = new ListarUsuariosSolicitud(Guid.Empty, Page: 1, PageSize: 10);

        var resultado = await controlador.Listar(solicitud, perfil: null, default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        var api = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Contains("IdCompania", api.Resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Listar_IdPerfilesConGuidEmpty_RetornaBadRequest()
    {
        var controlador = CrearControlador();
        var solicitud = new ListarUsuariosSolicitud(
            Guid.NewGuid(),
            Page: 1,
            PageSize: 10,
            IdPerfiles: new List<Guid> { Guid.NewGuid(), Guid.Empty });

        var resultado = await controlador.Listar(solicitud, perfil: null, default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        var api = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Contains("perfil", api.Resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Listar_ParametroPerfilInvocaServicioPerfiles()
    {
        var idCompania = Guid.NewGuid();
        var idPerfilParam = Guid.NewGuid();
        _mockServicioPerfilUsuario
            .Setup(s => s.ObtenerUsuariosPorPerfilesAsync(
                It.Is<List<Guid>>(l => l.Count == 1 && l[0] == idPerfilParam),
                idCompania,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid>());

        var controlador = CrearControlador();
        var solicitud = new ListarUsuariosSolicitud(idCompania, Page: 1, PageSize: 10, IdPerfiles: null);

        await controlador.Listar(solicitud, perfil: idPerfilParam, default);

        _mockServicioPerfilUsuario.Verify(
            s => s.ObtenerUsuariosPorPerfilesAsync(
                It.Is<List<Guid>>(l => l.Count == 1 && l[0] == idPerfilParam),
                idCompania,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Listar_DatosValidos_RetornaOk()
    {
        var idCompania = Guid.NewGuid();
        var usuario = new Entidades.Usuario("u@b.com", "N", "A", Entidades.TipoUsuario.Interno, idCompania);
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerConPaginacionAsync(It.IsAny<ObtenerUsuariosOpciones>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Entidades.Usuario> { usuario }, 1));
        _mockServicioPerfilUsuario
            .Setup(s => s.ObtenerPerfilesActivosPorUsuariosAsync(It.IsAny<List<Guid>>(), idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, PerfilDto?>());

        var controlador = CrearControlador();
        var solicitud = new ListarUsuariosSolicitud(idCompania, Page: 1, PageSize: 10);

        var resultado = await controlador.Listar(solicitud, perfil: null, default);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var api = Assert.IsType<RespuestaApi<UsuariosPaginadosRespuesta>>(ok.Value);
        Assert.NotNull(api.Data);
        Assert.Single(api.Data!.Usuarios);
    }

    [Fact]
    public async Task Listar_ErrorEnCasoDeUso_RetornaErrorInterno()
    {
        var idCompania = Guid.NewGuid();
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerConPaginacionAsync(It.IsAny<ObtenerUsuariosOpciones>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db"));

        var controlador = CrearControlador();
        var solicitud = new ListarUsuariosSolicitud(idCompania, Page: 1, PageSize: 10);

        var resultado = await controlador.Listar(solicitud, perfil: null, default);

        var error = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, error.StatusCode);
    }

    [Fact]
    public async Task ObtenerPorId_UsuarioNoEncontrado_RetornaNotFound()
    {
        var id = Guid.NewGuid();
        _mockObtenerUsuario
            .Setup(x => x.EjecutarAsync(id, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UsuarioNoEncontradoException(id));

        var controlador = CrearControlador();
        var resultado = await controlador.ObtenerPorId(id, default);

        var notFound = Assert.IsType<NotFoundObjectResult>(resultado);
        var api = Assert.IsType<RespuestaApi>(notFound.Value);
        Assert.Equal(404, api.Resultado.Codigo);
    }

    [Fact]
    public async Task ObtenerPorId_Exito_RetornaOk()
    {
        var id = Guid.NewGuid();
        var respuesta = CrearUsuarioRespuestaPrueba(id);
        _mockObtenerUsuario
            .Setup(x => x.EjecutarAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var controlador = CrearControlador();
        var resultado = await controlador.ObtenerPorId(id, default);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var api = Assert.IsType<RespuestaApi<UsuarioRespuesta>>(ok.Value);
        Assert.Same(respuesta, api.Data);
    }

    [Fact]
    public async Task ObtenerPorJerarquia_SinSubEnToken_RetornaErrorInterno()
    {
        var controlador = CrearControlador();
        controlador.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity()) }
        };

        var resultado = await controlador.ObtenerPorJerarquia(null, null, null, default);

        var error = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, error.StatusCode);
    }

    [Fact]
    public async Task ObtenerPorJerarquia_Exito_RetornaOk()
    {
        var idUsuario = Guid.NewGuid();
        var lista = new List<UsuarioJerarquiaRespuesta>
        {
            new(idUsuario, 1, "N", "A")
        };
        _mockObtenerPorLugares
            .Setup(x => x.EjecutarAsync(idUsuario, It.IsAny<ObtenerUsuariosPorLugaresSolicitud>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(lista);

        var controlador = CrearControlador();
        ConfigurarUsuarioConSub(controlador, idUsuario);
        var resultado = await controlador.ObtenerPorJerarquia(null, new List<Guid> { Guid.NewGuid() }, null, default);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var api = Assert.IsType<RespuestaApi<List<UsuarioJerarquiaRespuesta>>>(ok.Value);
        Assert.Same(lista, api.Data);
    }

    [Fact]
    public async Task ObtenerPorJerarquia_InvalidOperation_RetornaBadRequest()
    {
        var idUsuario = Guid.NewGuid();
        _mockObtenerPorLugares
            .Setup(x => x.EjecutarAsync(It.IsAny<Guid>(), It.IsAny<ObtenerUsuariosPorLugaresSolicitud>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("regla"));

        var controlador = CrearControlador();
        ConfigurarUsuarioConSub(controlador, idUsuario);
        var resultado = await controlador.ObtenerPorJerarquia(null, new List<Guid>(), null, default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task ObtenerPorPerfilYLugares_SinPerfil_RetornaBadRequest()
    {
        var controlador = CrearControlador();
        ConfigurarUsuarioConSub(controlador);
        var resultado = await controlador.ObtenerPorPerfilYLugares(null, null, null, default);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task ObtenerPorPerfilYLugares_SoloGuidEmpty_RetornaBadRequest()
    {
        var controlador = CrearControlador();
        ConfigurarUsuarioConSub(controlador);
        var resultado = await controlador.ObtenerPorPerfilYLugares(
            null,
            new List<Guid> { Guid.Empty },
            null,
            default);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task ObtenerPorPerfilYLugares_IdAffinityResuelveALugar()
    {
        var idUsuario = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        const int idAffinity = 99;

        _mockObtenerLugarPorAffinity
            .Setup(x => x.EjecutarAsync(idAffinity, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LugarDetalleDto(
                IdLugar: idLugar,
                IdCompania: Guid.NewGuid(),
                IdZona: Guid.NewGuid(),
                IdLugarPadre: null,
                CodigoLugar: "L1",
                NombreLugar: "Lugar",
                Activo: true,
                IdAffinity: idAffinity));

        _mockObtenerPorPerfilYLugares
            .Setup(x => x.EjecutarAsync(
                idUsuario,
                It.IsAny<ObtenerUsuariosPorPerfilYLugaresSolicitud>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UsuarioJerarquiaRespuesta>());

        var controlador = CrearControlador();
        ConfigurarUsuarioConSub(controlador, idUsuario);
        await controlador.ObtenerPorPerfilYLugares(
            null,
            new List<Guid> { idPerfil },
            new List<string> { idAffinity.ToString() },
            default);

        _mockObtenerPorPerfilYLugares.Verify(
            x => x.EjecutarAsync(
                idUsuario,
                It.Is<ObtenerUsuariosPorPerfilYLugaresSolicitud>(s =>
                    s.IdPerfiles.Count == 1
                    && s.IdPerfiles[0] == idPerfil
                    && s.IdLugares.Count == 1
                    && s.IdLugares[0] == idLugar),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPorPerfilYLugares_ConGuidEnLugares_RetornaOk()
    {
        var idUsuario = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        var respuesta = new List<UsuarioJerarquiaRespuesta> { new(idUsuario, null, "X", "Y") };

        _mockObtenerPorPerfilYLugares
            .Setup(x => x.EjecutarAsync(
                idUsuario,
                It.Is<ObtenerUsuariosPorPerfilYLugaresSolicitud>(s =>
                    s.IdLugares.Count == 1 && s.IdLugares[0] == idLugar),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var controlador = CrearControlador();
        ConfigurarUsuarioConSub(controlador, idUsuario);
        var resultado = await controlador.ObtenerPorPerfilYLugares(
            null,
            new List<Guid> { idPerfil },
            new List<string> { idLugar.ToString() },
            default);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var api = Assert.IsType<RespuestaApi<List<UsuarioJerarquiaRespuesta>>>(ok.Value);
        Assert.Same(respuesta, api.Data);
    }
}
