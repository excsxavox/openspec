using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Digitalizacion.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarDigitalizacionCasoDeUso"/>.
/// Cubre mapeo de Documentos=DIGITALIZADOS, Estados→EstadosAffinity y NoForzarEstadoCompletadoPorDefecto.
/// </summary>
public class ConsultarDigitalizacionCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IConsultarVentasConClienteCasoDeUso> _mockConsultarVentas;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IDocumentoRepositorio> _mockDocumentoRepositorio;
    private readonly Mock<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IConversionCodigosAffinityServicio> _mockConversionCodigosAffinityServicio;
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
        _mockConversionCodigosAffinityServicio = new Mock<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IConversionCodigosAffinityServicio>();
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
            _mockConversionCodigosAffinityServicio.Object,
            _mockServicioUsuarios.Object,
            _mockServicioCatalogos.Object,
            _mockServicioEstadoContratoResumido.Object,
            _mockLogger.Object);
    }

    /// <summary>
    /// Cuando Documentos = "DIGITALIZADOS" y Estados tiene valores, el request al caso de uso de ventas
    /// debe tener SoloVentasConDocumentoConNumeroCertificado = true, EstadosAffinity con esos valores y NoForzarEstadoCompletadoPorDefecto = true.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConDocumentosDigitalizadosYEstados_DeberiaPasarRequestConSoloDigitalizadosYEstadosAffinity()
    {
        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        var solicitud = new ConsultarDigitalizacionSolicitud(
            Documentos: "DIGITALIZADOS",
            Estados: new[] { "Vigente", "Anulado" });

        var casoDeUso = CrearCasoDeUso();
        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.True(capturedRequest.NoForzarEstadoCompletadoPorDefecto);
        Assert.True(capturedRequest.SoloVentasConDocumentoConNumeroCertificado);
        Assert.NotNull(capturedRequest.EstadosAffinity);
        Assert.Contains("Vigente", capturedRequest.EstadosAffinity);
        Assert.Contains("Anulado", capturedRequest.EstadosAffinity);
    }

    /// <summary>
    /// Cuando Documentos es null o no "DIGITALIZADOS", no debe setear SoloVentasConDocumentoConNumeroCertificado.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinDocumentosDigitalizados_NoDeberiaSetearSoloVentasConCertificado()
    {
        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        var solicitud = new ConsultarDigitalizacionSolicitud(Documentos: "Pendientes");

        var casoDeUso = CrearCasoDeUso();
        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.True(capturedRequest.NoForzarEstadoCompletadoPorDefecto);
        Assert.Null(capturedRequest.SoloVentasConDocumentoConNumeroCertificado);
    }

    /// <summary>
    /// Cuando Estados es null o vacío, no debe aplicar filtro EstadosAffinity.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinEstados_NoDeberiaSetearEstadosAffinity()
    {
        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        var solicitud = new ConsultarDigitalizacionSolicitud(Estados: null);

        var casoDeUso = CrearCasoDeUso();
        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.True(capturedRequest.NoForzarEstadoCompletadoPorDefecto);
        Assert.Null(capturedRequest.EstadosAffinity);
    }
}
