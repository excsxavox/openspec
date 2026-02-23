using Moq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso.Helpers;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;

namespace SaludSa.Usuarios.Api.PruebasUnitarias.PuntosFinales.Usuario.v1;

/// <summary>
/// Pruebas unitarias para UsuarioComandoControlador (validaciones de Crear, Actualizar, CambiarEstado).
/// </summary>
public class UsuarioComandoControladorPruebasUnitarias
{
    private readonly Mock<IUsuarioRepositorio> _mockUsuarioRepositorio;
    private readonly Mock<ICompaniaRepositorio> _mockCompaniaRepositorio;
    private readonly Mock<ICompaniaNegocioRepositorio> _mockCompaniaNegocioRepositorio;
    private readonly Mock<IJerarquiaZonaRepositorio> _mockJerarquiaZonaRepositorio;
    private readonly Mock<ILugarRepositorio> _mockLugarRepositorio;
    private readonly Mock<IUsuarioZonaRepositorio> _mockUsuarioZonaRepositorio;
    private readonly Mock<IUsuarioLugarRepositorio> _mockUsuarioLugarRepositorio;
    private readonly Mock<IServicioHash> _mockServicioHash;
    private readonly Mock<IServicioPerfilUsuario> _mockServicioPerfilUsuario;
    private readonly Mock<IServicioExternalEntraId> _mockServicioExternalEntraId;
    private readonly Mock<IServicioInternalEntraId> _mockServicioInternalEntraId;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly JerarquiaHelper _jerarquiaHelper;
    private readonly CrearUsuarioCasoDeUso _crearUsuarioCasoDeUso;
    private readonly ActualizarUsuarioCasoDeUso _actualizarUsuarioCasoDeUso;
    private readonly CambiarEstadoUsuarioCasoDeUso _cambiarEstadoUsuarioCasoDeUso;
    private readonly Mock<IAuditoriaPort> _mockAuditoria;

    public UsuarioComandoControladorPruebasUnitarias()
    {
        _mockUsuarioRepositorio = new Mock<IUsuarioRepositorio>();
        _mockCompaniaRepositorio = new Mock<ICompaniaRepositorio>();
        _mockCompaniaNegocioRepositorio = new Mock<ICompaniaNegocioRepositorio>();
        _mockJerarquiaZonaRepositorio = new Mock<IJerarquiaZonaRepositorio>();
        _mockLugarRepositorio = new Mock<ILugarRepositorio>();
        _mockUsuarioZonaRepositorio = new Mock<IUsuarioZonaRepositorio>();
        _mockUsuarioLugarRepositorio = new Mock<IUsuarioLugarRepositorio>();
        _mockServicioHash = new Mock<IServicioHash>();
        _mockServicioPerfilUsuario = new Mock<IServicioPerfilUsuario>();
        _mockServicioExternalEntraId = new Mock<IServicioExternalEntraId>();
        _mockServicioInternalEntraId = new Mock<IServicioInternalEntraId>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockAuditoria = new Mock<IAuditoriaPort>();
        _jerarquiaHelper = new JerarquiaHelper(_mockJerarquiaZonaRepositorio.Object, _mockLugarRepositorio.Object);

        var datosCrear = new DatosCrearUsuarioCasoDeUso(
            _mockUsuarioRepositorio.Object,
            _mockCompaniaRepositorio.Object,
            _mockCompaniaNegocioRepositorio.Object,
            _mockJerarquiaZonaRepositorio.Object,
            _mockLugarRepositorio.Object,
            _mockUsuarioZonaRepositorio.Object,
            _mockUsuarioLugarRepositorio.Object,
            _mockServicioHash.Object,
            _mockServicioPerfilUsuario.Object,
            _mockServicioExternalEntraId.Object,
            _mockServicioInternalEntraId.Object,
            _mockLogger.Object,
            _jerarquiaHelper);
        _crearUsuarioCasoDeUso = new CrearUsuarioCasoDeUso(datosCrear);

        var datosActualizar = new DatosActualizarUsuarioCasoDeUso(
            _mockUsuarioRepositorio.Object,
            _mockJerarquiaZonaRepositorio.Object,
            _mockLugarRepositorio.Object,
            _mockUsuarioZonaRepositorio.Object,
            _mockUsuarioLugarRepositorio.Object,
            _mockServicioPerfilUsuario.Object,
            _mockLogger.Object,
            _jerarquiaHelper);
        _actualizarUsuarioCasoDeUso = new ActualizarUsuarioCasoDeUso(datosActualizar);

        _cambiarEstadoUsuarioCasoDeUso = new CambiarEstadoUsuarioCasoDeUso(_mockUsuarioRepositorio.Object);
    }

    private static void ConfigurarUsuarioAutenticado(UsuarioComandoControlador controlador, bool conIdCompania = false)
    {
        var claims = new List<Claim> { new Claim("sub", Guid.NewGuid().ToString()) };
        if (conIdCompania)
        {
            claims.Add(new Claim("id_compania", Guid.NewGuid().ToString()));
        }
        var identity = new ClaimsIdentity(claims, "TestAuthType");
        controlador.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
    }

    [Fact]
    public async Task Crear_SinIdCompaniaEnTokenNiEnRequest_DeberiaRetornarBadRequest()
    {
        var dto = new CrearUsuarioSolicitud(
            Nombres: "Nombre",
            Apellidos: "Apellido",
            Identificacion: "123",
            Correo: "test@test.com",
            Estado: true,
            IdPerfil: Guid.NewGuid(),
            IdCompania: null,
            IdZonaJerarquia: null,
            Lugares: null,
            TipoIdentificacion: Guid.NewGuid(),
            CodigoIdentificacion: "CED",
            CodigoUsuario: null);
        var controlador = new UsuarioComandoControlador(
            _crearUsuarioCasoDeUso,
            _actualizarUsuarioCasoDeUso,
            _cambiarEstadoUsuarioCasoDeUso,
            _mockLogger.Object,
            _mockAuditoria.Object);
        ConfigurarUsuarioAutenticado(controlador, conIdCompania: false);

        var resultado = await controlador.Crear(dto, default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.True(respuesta.Resultado.Codigo >= 400);
    }

    [Fact]
    public async Task Actualizar_IdRutaNoCoincideConCuerpo_DeberiaRetornarBadRequest()
    {
        var idRuta = Guid.NewGuid();
        var dto = new ActualizarUsuarioSolicitud(
            IdUsuario: Guid.NewGuid(),
            Nombres: "Nombre",
            Apellidos: "Apellido",
            Identificacion: "123",
            Estado: true,
            IdPerfil: Guid.NewGuid(),
            IdZonaJerarquia: null,
            Lugares: null,
            TipoIdentificacion: Guid.NewGuid(),
            CodigoIdentificacion: "CED",
            CodigoUsuario: null);
        var controlador = new UsuarioComandoControlador(
            _crearUsuarioCasoDeUso,
            _actualizarUsuarioCasoDeUso,
            _cambiarEstadoUsuarioCasoDeUso,
            _mockLogger.Object,
            _mockAuditoria.Object);
        ConfigurarUsuarioAutenticado(controlador);

        var resultado = await controlador.Actualizar(idRuta, dto, default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task CambiarEstado_IdRutaNoCoincideConCuerpo_DeberiaRetornarBadRequest()
    {
        var idRuta = Guid.NewGuid();
        var solicitud = new CambiarEstadoUsuarioSolicitud(IdUsuario: Guid.NewGuid(), Activo: false);
        var controlador = new UsuarioComandoControlador(
            _crearUsuarioCasoDeUso,
            _actualizarUsuarioCasoDeUso,
            _cambiarEstadoUsuarioCasoDeUso,
            _mockLogger.Object,
            _mockAuditoria.Object);
        ConfigurarUsuarioAutenticado(controlador);

        var resultado = await controlador.CambiarEstado(idRuta, solicitud, default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }
}
