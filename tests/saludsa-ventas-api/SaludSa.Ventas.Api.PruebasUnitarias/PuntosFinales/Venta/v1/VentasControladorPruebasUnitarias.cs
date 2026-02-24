using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Api.PruebasUnitarias.PuntosFinales.Venta.v1;

/// <summary>
/// Pruebas unitarias para <see cref="VentasControlador"/>.
/// </summary>
public class VentasControladorPruebasUnitarias
{
    private static ClaimsPrincipal CrearUsuarioConClaims(Guid idUsuario, Guid idCompania)
    {
        var claims = new List<Claim>
        {
            new Claim("sub", idUsuario.ToString()),
            new Claim("id_compania", idCompania.ToString())
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
    }

    private static VentasControlador CrearControlador(
        ILoggerPort logger,
        IConsultarVentasConClienteCasoDeUso consultarVentasConCliente,
        IExportarVentasExcelServicio exportarExcel,
        ObtenerVentaCompletaPorIdCasoDeUso obtenerVentaCompleta,
        IConsultarVentasCompletasCasoDeUso consultarVentasCompletas,
        IGenerarNombreArchivoDescargasServicio generarNombreArchivo,
        IServicioCompania servicioCompania,
        IServicioUsuarios servicioUsuarios,
        ClaimsPrincipal? user = null)
    {
        var controlador = new VentasControlador(
            logger,
            consultarVentasConCliente,
            exportarExcel,
            obtenerVentaCompleta,
            consultarVentasCompletas,
            generarNombreArchivo,
            servicioCompania,
            servicioUsuarios)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user ?? new ClaimsPrincipal() }
            }
        };
        return controlador;
    }

    private static ObtenerVentaCompletaPorIdCasoDeUso CrearObtenerVentaCompletaPorIdCasoDeUso()
    {
        var consultarDoc = new ConsultarDocumentosCasoDeUso(Mock.Of<IDocumentoRepositorio>(), Mock.Of<ILoggerPort>());
        var reposCliente = new RepositoriosCliente(
            Mock.Of<IInmuebleRepositorio>(),
            Mock.Of<IClienteRepositorio>(),
            Mock.Of<IIntervinienteRepositorio>(),
            Mock.Of<IContactoRepositorio>(),
            null);
        return new ObtenerVentaCompletaPorIdCasoDeUso(
            Mock.Of<IVentaRepositorio>(),
            consultarDoc,
            reposCliente,
            Mock.Of<ILoggerPort>());
    }

    #region Constructor

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var mockConsultar = new Mock<IConsultarVentasConClienteCasoDeUso>();
        var mockExportar = new Mock<IExportarVentasExcelServicio>();
        var mockCompletas = new Mock<IConsultarVentasCompletasCasoDeUso>();
        var mockNombreArchivo = new Mock<IGenerarNombreArchivoDescargasServicio>();
        var mockCompania = new Mock<IServicioCompania>();
        var mockUsuarios = new Mock<IServicioUsuarios>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new VentasControlador(
                null!,
                mockConsultar.Object,
                mockExportar.Object,
                CrearObtenerVentaCompletaPorIdCasoDeUso(),
                mockCompletas.Object,
                mockNombreArchivo.Object,
                mockCompania.Object,
                mockUsuarios.Object));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region ConsultarVentas

    [Fact]
    public async Task ConsultarVentas_ConUsuarioYVentasVacias_DeberiaRetornarOk()
    {
        var idUsuario = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var respuesta = RespuestaConsultaRepositorio<VentaConClienteDto>.SinPaginacion(new List<VentaConClienteDto>());
        var contextoZona = new ContextoZonaUsuarioDto(Guid.NewGuid(), EsUltimoNivel: true, IdsZonasVisibles: Array.Empty<Guid>());

        var mockLogger = new Mock<ILoggerPort>();
        var mockConsultar = new Mock<IConsultarVentasConClienteCasoDeUso>();
        mockConsultar
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarVentasConFiltrosClienteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);
        var mockExportar = new Mock<IExportarVentasExcelServicio>();
        var mockCompletas = new Mock<IConsultarVentasCompletasCasoDeUso>();
        var mockNombreArchivo = new Mock<IGenerarNombreArchivoDescargasServicio>();
        var mockCompania = new Mock<IServicioCompania>();
        var mockUsuarios = new Mock<IServicioUsuarios>();
        mockUsuarios
            .Setup(x => x.ObtenerContextoZonaUsuarioAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(contextoZona);

        var user = CrearUsuarioConClaims(idUsuario, idCompania);
        var controlador = CrearControlador(
            mockLogger.Object,
            mockConsultar.Object,
            mockExportar.Object,
            CrearObtenerVentaCompletaPorIdCasoDeUso(),
            mockCompletas.Object,
            mockNombreArchivo.Object,
            mockCompania.Object,
            mockUsuarios.Object,
            user);

        var resultado = await controlador.ConsultarVentas(request: null);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        mockConsultar.Verify(
            x => x.EjecutarAsync(It.Is<ConsultarVentasConFiltrosClienteRequest>(r => r.IdCompania == idCompania),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion
}
