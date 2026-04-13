using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;
using SaludSa.Usuarios.Infraestructura.Servicios;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using UsuarioDominio = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

namespace SaludSa.Usuarios.Api.PruebasUnitarias.PuntosFinales.Usuario.v1;

/// <summary>
/// Pruebas unitarias para <see cref="UsuarioMasivosControlador"/> (plantilla y exportación masiva).
/// </summary>
public class UsuarioMasivosControladorPruebasUnitarias
{
    private readonly Mock<IObtenerPlantillaUsuarioCasoDeUso> _mockObtenerPlantilla = new();
    private readonly Mock<IUsuarioRepositorio> _mockUsuarioRepositorio = new();
    private readonly Mock<IServicioPerfilUsuario> _mockServicioPerfilUsuario = new();
    private readonly Mock<ILoggerPort> _mockLogger = new();
    private readonly Mock<IAuditoriaPort> _mockAuditoria = new();
    private readonly ExportarUsuariosCasoDeUso _exportarUsuariosCasoDeUso;
    private readonly ExcelExportService _excelExportService;

    public UsuarioMasivosControladorPruebasUnitarias()
    {
        _exportarUsuariosCasoDeUso = new ExportarUsuariosCasoDeUso(
            _mockUsuarioRepositorio.Object,
            _mockServicioPerfilUsuario.Object);
        _excelExportService = new ExcelExportService(_mockLogger.Object);
    }

    private static void ConfigurarUsuario(
        UsuarioMasivosControlador controlador,
        bool incluirSub,
        bool incluirIdCompania = false,
        Guid? idCompaniaToken = null)
    {
        var claims = new List<Claim>();
        if (incluirSub)
        {
            claims.Add(new Claim("sub", Guid.NewGuid().ToString()));
        }

        if (incluirIdCompania)
        {
            claims.Add(new Claim("id_compania", (idCompaniaToken ?? Guid.NewGuid()).ToString()));
        }

        var identity = new ClaimsIdentity(claims, "TestAuthType");
        controlador.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
    }

    private UsuarioMasivosControlador CrearControlador()
    {
        return new UsuarioMasivosControlador(
            _mockObtenerPlantilla.Object,
            _exportarUsuariosCasoDeUso,
            _excelExportService,
            _mockLogger.Object,
            _mockAuditoria.Object);
    }

    [Fact]
    public async Task ObtenerPlantilla_IdCompaniaVacio_RetornaBadRequest()
    {
        var controlador = CrearControlador();
        ConfigurarUsuario(controlador, incluirSub: true);

        var resultado = await controlador.ObtenerPlantilla(Guid.Empty, default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
        Assert.Contains("IdCompania", respuesta.Resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ObtenerPlantilla_SinIdUsuarioEnToken_RetornaBadRequest()
    {
        var controlador = CrearControlador();
        ConfigurarUsuario(controlador, incluirSub: false);

        var resultado = await controlador.ObtenerPlantilla(Guid.NewGuid(), default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
        Assert.Contains("autentic", respuesta.Resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ObtenerPlantilla_GeneracionCorrecta_RetornaArchivoExcel()
    {
        var idCompania = Guid.NewGuid();
        var bytesPlantilla = new byte[] { 1, 2, 3 };
        _mockObtenerPlantilla
            .Setup(x => x.EjecutarAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(bytesPlantilla);

        var controlador = CrearControlador();
        ConfigurarUsuario(controlador, incluirSub: true, incluirIdCompania: true, idCompaniaToken: idCompania);

        var resultado = await controlador.ObtenerPlantilla(idCompania, default);

        var archivo = Assert.IsType<FileContentResult>(resultado);
        Assert.Equal(bytesPlantilla, archivo.FileContents);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", archivo.ContentType);
        Assert.Equal("plantilla usuarios.xlsx", archivo.FileDownloadName);
    }

    [Fact]
    public async Task ObtenerPlantilla_ErrorEnCasoDeUso_RetornaErrorInterno()
    {
        var idCompania = Guid.NewGuid();
        _mockObtenerPlantilla
            .Setup(x => x.EjecutarAsync(idCompania, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("fallo simulado"));

        var controlador = CrearControlador();
        ConfigurarUsuario(controlador, incluirSub: true);

        var resultado = await controlador.ObtenerPlantilla(idCompania, default);

        var error = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, error.StatusCode);
        var respuesta = Assert.IsType<RespuestaApi>(error.Value);
        Assert.Equal(500, respuesta.Resultado.Codigo);
    }

    [Fact]
    public async Task Exportar_IdCompaniaVacio_RetornaBadRequest()
    {
        var controlador = CrearControlador();
        var solicitud = new ExportarUsuariosSolicitud(Guid.Empty);

        var resultado = await controlador.Exportar(solicitud, perfil: null, default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
        Assert.Contains("IdCompania", respuesta.Resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Exportar_IdPerfilesConGuidEmpty_RetornaBadRequest()
    {
        var controlador = CrearControlador();
        var solicitud = new ExportarUsuariosSolicitud(
            Guid.NewGuid(),
            IdPerfiles: new List<Guid> { Guid.NewGuid(), Guid.Empty });

        var resultado = await controlador.Exportar(solicitud, perfil: null, default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
        Assert.Contains("perfil", respuesta.Resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Exportar_SinUsuarios_RetornaBadRequest()
    {
        var idCompania = Guid.NewGuid();
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerTodosConFiltrosAsync(
                idCompania,
                null,
                null,
                null,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UsuarioDominio>());

        var controlador = CrearControlador();
        var solicitud = new ExportarUsuariosSolicitud(idCompania);

        var resultado = await controlador.Exportar(solicitud, perfil: null, default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
        Assert.Contains("No se encontraron usuarios", respuesta.Resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Exportar_ConDatos_RetornaArchivoExcel()
    {
        var idCompania = Guid.NewGuid();
        var usuarioDominio = new UsuarioDominio("correo@test.com", "Nombre", "Apellido", TipoUsuario.Interno, idCompania);
        var idUsuario = usuarioDominio.IdUsuario;

        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerTodosConFiltrosAsync(
                idCompania,
                null,
                null,
                null,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UsuarioDominio> { usuarioDominio });

        _mockServicioPerfilUsuario
            .Setup(s => s.ObtenerPerfilesActivosPorUsuariosAsync(
                It.Is<List<Guid>>(l => l.Count == 1 && l[0] == idUsuario),
                idCompania,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, PerfilDto?>
            {
                [idUsuario] = new PerfilDto(
                    Guid.NewGuid(),
                    "COD",
                    "Perfil prueba",
                    "Desc",
                    idCompania,
                    Activo: true)
            });

        var controlador = CrearControlador();
        var solicitud = new ExportarUsuariosSolicitud(idCompania);

        var resultado = await controlador.Exportar(solicitud, perfil: null, default);

        var archivo = Assert.IsType<FileContentResult>(resultado);
        Assert.NotEmpty(archivo.FileContents);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", archivo.ContentType);
        Assert.StartsWith("Usuarios_", archivo.FileDownloadName, StringComparison.Ordinal);
        Assert.EndsWith(".xlsx", archivo.FileDownloadName, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Exportar_ParametroPerfilMapeaFiltroPorPerfiles()
    {
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var usuarioDominio = new UsuarioDominio("x@test.com", "N", "A", TipoUsuario.Interno, idCompania);

        _mockServicioPerfilUsuario
            .Setup(s => s.ObtenerUsuariosPorPerfilesAsync(
                It.Is<List<Guid>>(l => l.Count == 1 && l[0] == idPerfil),
                idCompania,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid> { usuarioDominio.IdUsuario });

        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerTodosConFiltrosAsync(
                idCompania,
                It.Is<List<Guid>?>(l => l != null && l.Count == 1 && l[0] == usuarioDominio.IdUsuario),
                null,
                null,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UsuarioDominio> { usuarioDominio });

        _mockServicioPerfilUsuario
            .Setup(s => s.ObtenerPerfilesActivosPorUsuariosAsync(
                It.IsAny<List<Guid>>(),
                idCompania,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, PerfilDto?>());

        var controlador = CrearControlador();
        var solicitud = new ExportarUsuariosSolicitud(idCompania, IdPerfiles: null);

        var resultado = await controlador.Exportar(solicitud, perfil: idPerfil, default);

        Assert.IsType<FileContentResult>(resultado);
        _mockServicioPerfilUsuario.Verify(
            s => s.ObtenerUsuariosPorPerfilesAsync(
                It.Is<List<Guid>>(l => l.Count == 1 && l[0] == idPerfil),
                idCompania,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Exportar_ErrorEnRepositorio_RetornaErrorInterno()
    {
        var idCompania = Guid.NewGuid();
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerTodosConFiltrosAsync(
                idCompania,
                null,
                null,
                null,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("error bd"));

        var controlador = CrearControlador();
        var solicitud = new ExportarUsuariosSolicitud(idCompania);

        var resultado = await controlador.Exportar(solicitud, perfil: null, default);

        var error = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, error.StatusCode);
    }
}
