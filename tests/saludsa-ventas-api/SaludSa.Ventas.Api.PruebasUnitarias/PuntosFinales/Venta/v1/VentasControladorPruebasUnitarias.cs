using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;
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
        return CrearObtenerVentaCompletaPorIdCasoDeUso(Mock.Of<IVentaRepositorio>());
    }

    private static ObtenerVentaCompletaPorIdCasoDeUso CrearObtenerVentaCompletaPorIdCasoDeUso(IVentaRepositorio ventaRepositorio)
    {
        var consultarDoc = new ConsultarDocumentosCasoDeUso(Mock.Of<IDocumentoRepositorio>(), Mock.Of<ILoggerPort>());
        var reposCliente = new RepositoriosCliente(
            Mock.Of<IInmuebleRepositorio>(),
            Mock.Of<IClienteRepositorio>(),
            Mock.Of<IIntervinienteRepositorio>(),
            Mock.Of<IContactoRepositorio>(),
            null);
        return new ObtenerVentaCompletaPorIdCasoDeUso(
            ventaRepositorio,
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

    [Fact]
    public async Task ConsultarVentas_ConIgnorarZonificacion_NoFiltraPorVendedor()
    {
        var idUsuario = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var respuesta = RespuestaConsultaRepositorio<VentaConClienteDto>.SinPaginacion(new List<VentaConClienteDto>());
        var contextoZona = new ContextoZonaUsuarioDto(
            Guid.NewGuid(),
            EsUltimoNivel: false,
            IdsZonasVisibles: Array.Empty<Guid>(),
            IgnorarZonificacion: true);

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

        await controlador.ConsultarVentas(request: null);

        mockConsultar.Verify(
            x => x.EjecutarAsync(It.Is<ConsultarVentasConFiltrosClienteRequest>(r => r.IdVendedor == null),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarVentas_ConEsUltimoNivel_DeberiaFiltrarPorIdVendedor()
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

        await controlador.ConsultarVentas(request: null);

        mockConsultar.Verify(
            x => x.EjecutarAsync(It.Is<ConsultarVentasConFiltrosClienteRequest>(r => r.IdVendedor == idUsuario),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarVentas_ConIdLugarYSoloEsteLugar_DeberiaPasarIdLugarEnRequest()
    {
        var idUsuario = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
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

        var request = new SaludSa.Ventas.Api.PuntosFinales.Venta.v1.ConsultarVentasRequest { IdLugar = idLugar, SoloEsteLugar = true };
        await controlador.ConsultarVentas(request);

        mockConsultar.Verify(
            x => x.EjecutarAsync(It.Is<ConsultarVentasConFiltrosClienteRequest>(r => r.IdLugar == idLugar && r.IdsLugares == null),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarVentas_ConIdsZonasVisiblesYSoloZonasHijas_DeberiaExcluirIdZonaDelFiltro()
    {
        var idUsuario = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var idZonaHija = Guid.NewGuid();
        var respuesta = RespuestaConsultaRepositorio<VentaConClienteDto>.SinPaginacion(new List<VentaConClienteDto>());
        var contextoZona = new ContextoZonaUsuarioDto(
            idZona,
            EsUltimoNivel: false,
            IdsZonasVisibles: new[] { idZona, idZonaHija });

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

        var request = new SaludSa.Ventas.Api.PuntosFinales.Venta.v1.ConsultarVentasRequest { SoloZonasHijas = true };
        await controlador.ConsultarVentas(request);

        mockConsultar.Verify(
            x => x.EjecutarAsync(It.Is<ConsultarVentasConFiltrosClienteRequest>(r =>
                    r.IdsJerarquiaZona != null && r.IdsJerarquiaZona.Count() == 1 && r.IdsJerarquiaZona.Contains(idZonaHija) && !r.IdsJerarquiaZona.Contains(idZona)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarVentas_ConIdLugarYObtenerIdsLugares_DeberiaPasarIdsLugaresEnRequest()
    {
        var idUsuario = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        var idLugarHijo = Guid.NewGuid();
        var idsLugares = new List<Guid> { idLugar, idLugarHijo };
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
        mockUsuarios
            .Setup(x => x.ObtenerIdsLugaresIncluyendoHijosAsync(idLugar, idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(idsLugares);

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

        var request = new SaludSa.Ventas.Api.PuntosFinales.Venta.v1.ConsultarVentasRequest { IdLugar = idLugar, SoloEsteLugar = false };
        await controlador.ConsultarVentas(request);

        mockConsultar.Verify(
            x => x.EjecutarAsync(It.Is<ConsultarVentasConFiltrosClienteRequest>(r =>
                    r.IdLugar == null && r.IdsLugares != null && r.IdsLugares.Count() == 2),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region ObtenerVentaCompletaPorId

    [Fact]
    public async Task ObtenerVentaCompletaPorId_NoEncontrado_DeberiaRetornar404()
    {
        var idUsuario = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var contextoZona = new ContextoZonaUsuarioDto(Guid.NewGuid(), EsUltimoNivel: true, IdsZonasVisibles: Array.Empty<Guid>());

        var mockLogger = new Mock<ILoggerPort>();
        var mockConsultar = new Mock<IConsultarVentasConClienteCasoDeUso>();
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

        var resultado = await controlador.ObtenerVentaCompletaPorId(idVenta);

        var notFound = Assert.IsType<NotFoundObjectResult>(resultado);
        Assert.NotNull(notFound.Value);
    }

    [Fact]
    public async Task ObtenerVentaCompletaPorId_ErrorEnRepositorio_DeberiaRetornarBadRequest()
    {
        var idUsuario = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var contextoZona = new ContextoZonaUsuarioDto(Guid.NewGuid(), EsUltimoNivel: true, IdsZonasVisibles: Array.Empty<Guid>());

        var mockRepo = new Mock<IVentaRepositorio>();
        mockRepo
            .Setup(x => x.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var mockLogger = new Mock<ILoggerPort>();
        var mockConsultar = new Mock<IConsultarVentasConClienteCasoDeUso>();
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
            CrearObtenerVentaCompletaPorIdCasoDeUso(mockRepo.Object),
            mockCompletas.Object,
            mockNombreArchivo.Object,
            mockCompania.Object,
            mockUsuarios.Object,
            user);

        var resultado = await controlador.ObtenerVentaCompletaPorId(idVenta);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    #endregion

    #region ExportarVentasExcel

    [Fact]
    public async Task ExportarVentasExcel_SinVentas_DeberiaRetornarBadRequest()
    {
        var idUsuario = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var contextoZona = new ContextoZonaUsuarioDto(Guid.NewGuid(), EsUltimoNivel: true, IdsZonasVisibles: Array.Empty<Guid>());
        var respuestaVacia = RespuestaConsultaRepositorio<VentaConClienteDto>.SinPaginacion(new List<VentaConClienteDto>());

        var mockLogger = new Mock<ILoggerPort>();
        var mockConsultar = new Mock<IConsultarVentasConClienteCasoDeUso>();
        mockConsultar
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarVentasConFiltrosClienteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaVacia);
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

        var resultado = await controlador.ExportarVentasExcel(request: null);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task ExportarVentasExcel_ConVentas_DeberiaRetornarFile()
    {
        var idUsuario = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var contextoZona = new ContextoZonaUsuarioDto(Guid.NewGuid(), EsUltimoNivel: true, IdsZonasVisibles: Array.Empty<Guid>());
        var unaVenta = new VentaConClienteDto(
            IdVentas: Guid.NewGuid(),
            IdProducto: null,
            NombreProducto: null,
            FechaVenta: null,
            FechaCreacion: null,
            IdGrupoProducto: null,
            NombreGrupoProducto: null,
            IdPlan: null,
            NombrePlan: null,
            IdVendedor: idUsuario,
            NombreVendedor: null,
            Vendedor: null,
            IdCliente: Guid.NewGuid(),
            NombreCliente: "Cliente",
            Cliente: null,
            IdCatEstado: "P",
            Estado: "Pendiente",
            IdCatTipoMetodoPago: null,
            TipoDeCuenta: null,
            IdCatTipoVenta: null,
            TipoDeVenta: null,
            MontoPago: null,
            IdJerarquiaZona: Guid.NewGuid(),
            NombreJerarquiaZona: null,
            JerarquiaZonificacion: null,
            Zonificacion: null,
            IdLugar: Guid.NewGuid(),
            NombreLugar: "Sucursal",
            Lugar: null,
            Sucursal: "Sucursal");
        var respuestaConDatos = RespuestaConsultaRepositorio<VentaConClienteDto>.SinPaginacion(new List<VentaConClienteDto> { unaVenta });

        using var stream = new MemoryStream();
        var mockLogger = new Mock<ILoggerPort>();
        var mockConsultar = new Mock<IConsultarVentasConClienteCasoDeUso>();
        mockConsultar
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarVentasConFiltrosClienteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaConDatos);
        var mockExportar = new Mock<IExportarVentasExcelServicio>();
        mockExportar
            .Setup(x => x.GenerarExcelAsync(It.IsAny<IEnumerable<VentaConClienteDto>>(), It.IsAny<Dictionary<string, string>?>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(stream);
        var mockCompletas = new Mock<IConsultarVentasCompletasCasoDeUso>();
        var mockNombreArchivo = new Mock<IGenerarNombreArchivoDescargasServicio>();
        mockNombreArchivo
            .Setup(x => x.GenerarNombreArchivoYRegistrarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("ventas_exportacion.xlsx");
        var mockCompania = new Mock<IServicioCompania>();
        mockCompania
            .Setup(x => x.ObtenerNombreCompaniaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Compania"));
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

        var resultado = await controlador.ExportarVentasExcel(request: null);

        var fileResult = Assert.IsType<FileStreamResult>(resultado);
        Assert.NotNull(fileResult.FileStream);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileResult.ContentType);
    }

    [Fact]
    public async Task ExportarVentasExcel_LanzaUnauthorizedAccessException_DeberiaManejarError()
    {
        var idUsuario = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var mockLogger = new Mock<ILoggerPort>();
        var mockConsultar = new Mock<IConsultarVentasConClienteCasoDeUso>();
        var mockExportar = new Mock<IExportarVentasExcelServicio>();
        var mockCompletas = new Mock<IConsultarVentasCompletasCasoDeUso>();
        var mockNombreArchivo = new Mock<IGenerarNombreArchivoDescargasServicio>();
        var mockCompania = new Mock<IServicioCompania>();
        var mockUsuarios = new Mock<IServicioUsuarios>();
        mockUsuarios
            .Setup(x => x.ObtenerContextoZonaUsuarioAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("Sin permiso"));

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

        var resultado = await controlador.ExportarVentasExcel(request: null);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    #endregion

    #region ConsultarVentasPorCliente

    [Fact]
    public async Task ConsultarVentasPorCliente_ConNumeroIdentificacion_DeberiaRetornarOk()
    {
        var idUsuario = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var responseDto = new ConsultarVentasCompletasResponseDto { Datos = new List<VentaCompletaDto>() };

        var mockLogger = new Mock<ILoggerPort>();
        var mockConsultar = new Mock<IConsultarVentasConClienteCasoDeUso>();
        var mockExportar = new Mock<IExportarVentasExcelServicio>();
        var mockCompletas = new Mock<IConsultarVentasCompletasCasoDeUso>();
        mockCompletas
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarVentasCompletasOrquestadoRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<ConsultarVentasCompletasResponseDto>.Exito(responseDto));
        var mockNombreArchivo = new Mock<IGenerarNombreArchivoDescargasServicio>();
        var mockCompania = new Mock<IServicioCompania>();
        var mockUsuarios = new Mock<IServicioUsuarios>();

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

        var request = new ConsultarVentasPorClienteRequest { NumeroIdentificacion = "1234567890" };
        var resultado = await controlador.ConsultarVentasPorCliente(request, pagina: null, tamanoPagina: null);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
    }

    [Fact]
    public async Task ConsultarVentasPorCliente_RequestNull_DeberiaRetornarBadRequest()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var controlador = CrearControlador(
            mockLogger.Object,
            new Mock<IConsultarVentasConClienteCasoDeUso>().Object,
            new Mock<IExportarVentasExcelServicio>().Object,
            CrearObtenerVentaCompletaPorIdCasoDeUso(),
            new Mock<IConsultarVentasCompletasCasoDeUso>().Object,
            new Mock<IGenerarNombreArchivoDescargasServicio>().Object,
            new Mock<IServicioCompania>().Object,
            new Mock<IServicioUsuarios>().Object,
            CrearUsuarioConClaims(Guid.NewGuid(), Guid.NewGuid()));

        var resultado = await controlador.ConsultarVentasPorCliente(null!, null, null);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task ConsultarVentasPorCliente_NumeroIdentificacionVacio_DeberiaRetornarBadRequest()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var controlador = CrearControlador(
            mockLogger.Object,
            new Mock<IConsultarVentasConClienteCasoDeUso>().Object,
            new Mock<IExportarVentasExcelServicio>().Object,
            CrearObtenerVentaCompletaPorIdCasoDeUso(),
            new Mock<IConsultarVentasCompletasCasoDeUso>().Object,
            new Mock<IGenerarNombreArchivoDescargasServicio>().Object,
            new Mock<IServicioCompania>().Object,
            new Mock<IServicioUsuarios>().Object,
            CrearUsuarioConClaims(Guid.NewGuid(), Guid.NewGuid()));

        var request = new ConsultarVentasPorClienteRequest { NumeroIdentificacion = "" };
        var resultado = await controlador.ConsultarVentasPorCliente(request, null, null);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task ConsultarVentasPorCliente_EsFallido_DeberiaRetornarBadRequest()
    {
        var idUsuario = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var mockLogger = new Mock<ILoggerPort>();
        var mockConsultar = new Mock<IConsultarVentasConClienteCasoDeUso>();
        var mockExportar = new Mock<IExportarVentasExcelServicio>();
        var mockCompletas = new Mock<IConsultarVentasCompletasCasoDeUso>();
        mockCompletas
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarVentasCompletasOrquestadoRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<ConsultarVentasCompletasResponseDto>.Fallo("Error al consultar"));
        var mockNombreArchivo = new Mock<IGenerarNombreArchivoDescargasServicio>();
        var mockCompania = new Mock<IServicioCompania>();
        var mockUsuarios = new Mock<IServicioUsuarios>();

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

        var request = new ConsultarVentasPorClienteRequest { NumeroIdentificacion = "123" };
        var resultado = await controlador.ConsultarVentasPorCliente(request, null, null);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task ConsultarVentasPorCliente_SinIdCompania_DeberiaRetornarBadRequest()
    {
        var idUsuario = Guid.NewGuid();
        var userSinCompania = new ClaimsPrincipal(new ClaimsIdentity(
            new List<Claim> { new Claim("sub", idUsuario.ToString()) },
            "Test"));

        var mockLogger = new Mock<ILoggerPort>();
        var controlador = CrearControlador(
            mockLogger.Object,
            new Mock<IConsultarVentasConClienteCasoDeUso>().Object,
            new Mock<IExportarVentasExcelServicio>().Object,
            CrearObtenerVentaCompletaPorIdCasoDeUso(),
            new Mock<IConsultarVentasCompletasCasoDeUso>().Object,
            new Mock<IGenerarNombreArchivoDescargasServicio>().Object,
            new Mock<IServicioCompania>().Object,
            new Mock<IServicioUsuarios>().Object,
            userSinCompania);

        var request = new ConsultarVentasPorClienteRequest { NumeroIdentificacion = "1234567890" };
        var resultado = await controlador.ConsultarVentasPorCliente(request, null, null);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    #endregion
}
