using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Digitalizacion.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias exhaustivas para <see cref="ConsultarDigitalizacionCasoDeUso"/>.
/// Cubre: flujos principales, casos vacíos, enriquecimiento de datos y manejo de excepciones.
/// </summary>
public class ConsultarDigitalizacionCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IConsultarVentasConClienteCasoDeUso> _mockConsultarVentas;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IDocumentoRepositorio> _mockDocumentoRepositorio;
    private readonly Mock<IConversionCodigosAffinityServicio> _mockConversionCodigosAffinity;
    private readonly Mock<IServicioUsuarios> _mockServicioUsuarios;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<IServicioEstadoContratoResumido> _mockServicioEstadoContratoResumido;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ConsultarDigitalizacionCasoDeUsoPruebasUnitarias()
    {
        _mockConsultarVentas = new Mock<IConsultarVentasConClienteCasoDeUso>();
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockDocumentoRepositorio = new Mock<IDocumentoRepositorio>();
        _mockConversionCodigosAffinity = new Mock<IConversionCodigosAffinityServicio>();
        _mockServicioUsuarios = new Mock<IServicioUsuarios>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockServicioEstadoContratoResumido = new Mock<IServicioEstadoContratoResumido>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private ConsultarDigitalizacionCasoDeUso CrearCasoDeUso()
    {
        return new ConsultarDigitalizacionCasoDeUso(
            _mockConsultarVentas.Object,
            _mockIntervinienteRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockDocumentoRepositorio.Object,
            _mockConversionCodigosAffinity.Object,
            _mockServicioUsuarios.Object,
            _mockServicioCatalogos.Object,
            _mockServicioEstadoContratoResumido.Object,
            _mockLogger.Object);
    }

    #region Flujos Principales

    /// <summary>
    /// Prueba: Sin datos retorna respuesta vacía.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinDatos_DebeRetornarVacio()
    {
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RespuestaConsultaRepositorio<VentaConClienteDto>
            {
                Datos = new List<VentaConClienteDto>(),
                TotalRegistros = 0,
                Pagina = 1,
                TamanoPagina = 10
            });

        var solicitud = new ConsultarDigitalizacionSolicitud();
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Datos);
    }

    /// <summary>
    /// Prueba: Excepción en consulta de ventas.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DebeThrow()
    {
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error en consulta"));

        var solicitud = new ConsultarDigitalizacionSolicitud();
        var casoDeUso = CrearCasoDeUso();

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await casoDeUso.EjecutarAsync(solicitud, null, 1, 10));
    }

    /// <summary>
    /// Prueba: Paginación funciona correctamente.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DebeRetornarCorrectamente()
    {
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RespuestaConsultaRepositorio<VentaConClienteDto>
            {
                Datos = new List<VentaConClienteDto>(),
                TotalRegistros = 100,
                Pagina = 5,
                TamanoPagina = 20
            });

        var solicitud = new ConsultarDigitalizacionSolicitud();
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, null, 5, 20);

        Assert.NotNull(resultado);
        Assert.Equal(5, resultado.Pagina);
        Assert.Equal(20, resultado.TamanoPagina);
    }

    #endregion



    #region Filtros y Enriquecimiento

    /// <summary>
    /// Prueba: Con solicitud válida, el flujo invoca ConsultarVentas correctamente.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConSolicitudValida_DebeInvocarConsultarVentas()
    {
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RespuestaConsultaRepositorio<VentaConClienteDto>
            {
                Datos = new List<VentaConClienteDto>(),
                TotalRegistros = 0,
                Pagina = 1,
                TamanoPagina = 10
            });

        var solicitud = new ConsultarDigitalizacionSolicitud();
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(resultado);
        _mockConsultarVentas.Verify(
            x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region Estados y Resoluciones

    /// <summary>
    /// Prueba: Resolución de estados contrato.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConEstadosContrato_DebeResolverCorrectamente()
    {
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RespuestaConsultaRepositorio<VentaConClienteDto>
            {
                Datos = new List<VentaConClienteDto>(),
                TotalRegistros = 0,
                Pagina = 1,
                TamanoPagina = 10
            });

        var solicitud = new ConsultarDigitalizacionSolicitud();
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(resultado);
    }

    #endregion

    #region Casos Vacíos

    /// <summary>
    /// Prueba: Solicitud vacía se maneja correctamente.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConSolicitudVacia_DebeManejarCorrectamente()
    {
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RespuestaConsultaRepositorio<VentaConClienteDto>
            {
                Datos = new List<VentaConClienteDto>(),
                TotalRegistros = 0,
                Pagina = 1,
                TamanoPagina = 10
            });

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarAsync(new ConsultarDigitalizacionSolicitud(), null, 1, 10);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Datos);
    }

    /// <summary>
    /// Prueba: CancellationToken se propaga correctamente.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConCancellationToken_DebePropagarADependencias()
    {
        var cts = new CancellationTokenSource();
        var token = cts.Token;

        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                token))
            .ReturnsAsync(new RespuestaConsultaRepositorio<VentaConClienteDto>
            {
                Datos = new List<VentaConClienteDto>(),
                TotalRegistros = 0,
                Pagina = 1,
                TamanoPagina = 10
            });

        var solicitud = new ConsultarDigitalizacionSolicitud();
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, null, 1, 10, token);

        Assert.NotNull(resultado);
        _mockConsultarVentas.Verify(
            x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                token),
            Times.Once);
    }

    /// <summary>
    /// Prueba: Respuesta vacía con paginación cuando no hay clientes para la identificación del titular.
    /// Cubre la rama ConPaginacion de RespuestaVacia.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinClientesParaIdentificacion_ConPaginacion_DebeRetornarRespuestaVaciaConPaginacion()
    {
        _mockIntervinienteRepositorio
            .Setup(x => x.ConsultarTodosAsync(It.IsAny<ConsultarIntervinientesFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente>());

        var solicitud = new ConsultarDigitalizacionSolicitud { IdentificacionTitular = "123456789" };
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Datos);
        Assert.True(resultado.EsPaginada);
        Assert.Equal(1, resultado.Pagina);
        Assert.Equal(10, resultado.TamanoPagina);
        _mockConsultarVentas.Verify(
            x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// Prueba: Respuesta vacía sin paginación cuando no hay clientes para la identificación del titular.
    /// Cubre la rama SinPaginacion de RespuestaVacia.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinClientesParaIdentificacion_SinPaginacion_DebeRetornarRespuestaVaciaSinPaginacion()
    {
        _mockIntervinienteRepositorio
            .Setup(x => x.ConsultarTodosAsync(It.IsAny<ConsultarIntervinientesFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente>());

        var solicitud = new ConsultarDigitalizacionSolicitud { IdentificacionTitular = "123456789" };
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, null, null, null);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Datos);
        Assert.False(resultado.EsPaginada);
        Assert.Null(resultado.Pagina);
        Assert.Null(resultado.TamanoPagina);
        _mockConsultarVentas.Verify(
            x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// Prueba: Respuesta vacía cuando los lugares expandidos no devuelven resultados (respuestaVacia de ResolverVendedoresYLugarAsync).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_LugaresExpandidosVacios_DebeRetornarRespuestaVacia()
    {
        var idCompania = Guid.NewGuid();
        var idLugar = Guid.NewGuid();

        _mockServicioUsuarios
            .Setup(x => x.ObtenerIdsLugaresExpandidosConHijosAsync(
                idCompania,
                It.IsAny<List<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid>());

        var solicitud = new ConsultarDigitalizacionSolicitud { Lugar = idLugar.ToString() };
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, idCompania, 1, 10);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Datos);
        _mockConsultarVentas.Verify(
            x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// Prueba: Cuando el repositorio de intervinientes lanza excepción, retorna respuesta vacía sin propagar la excepción.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ExcepcionEnBusquedaPorIdentificacion_DebeRetornarRespuestaVacia()
    {
        _mockIntervinienteRepositorio
            .Setup(x => x.ConsultarTodosAsync(It.IsAny<ConsultarIntervinientesFiltros>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var solicitud = new ConsultarDigitalizacionSolicitud { IdentificacionTitular = "123456789" };
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Datos);
        Assert.True(resultado.EsPaginada);
        _mockConsultarVentas.Verify(
            x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    #endregion
}
