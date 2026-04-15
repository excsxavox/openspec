using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Constantes;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;
using ZonificacionVentaEntidad = SaludSa.Ventas.Core.ZonificacionVenta.Entidades.ZonificacionVenta;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas del caso de uso del dashboard de métricas de ventas.
/// </summary>
public class ConsultarMetricasVentasDashboardCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IResolvedorPerfilMetricasVentas> _mockResolvedor;
    private readonly Mock<IZonificacionVentaRepositorio> _mockZonificacionVentaRepositorio;
    private readonly Mock<IParametrizacionIncentivoRepositorio> _mockParametrizacion;
    private readonly ConsultarMetricasVentasCasoDeUso _consultarBase;
    private readonly ConsultarMetricasVentasDashboardCasoDeUso _sut;

    public ConsultarMetricasVentasDashboardCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IVentaRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockResolvedor = new Mock<IResolvedorPerfilMetricasVentas>();
        _mockZonificacionVentaRepositorio = new Mock<IZonificacionVentaRepositorio>();
        _mockParametrizacion = new Mock<IParametrizacionIncentivoRepositorio>();
        _consultarBase = new ConsultarMetricasVentasCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
        _sut = new ConsultarMetricasVentasDashboardCasoDeUso(
            _consultarBase,
            _mockResolvedor.Object,
            _mockRepositorio.Object,
            _mockZonificacionVentaRepositorio.Object,
            _mockParametrizacion.Object,
            _mockLogger.Object);
    }

    [Fact]
    public async Task EjecutarAsync_PerfilGerente_DeberiaRetornarBloqueGerente()
    {
        var idVendedor = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        _mockResolvedor
            .Setup(r => r.Resolver(It.IsAny<IReadOnlyList<string>>()))
            .Returns(MetricasVentasPerfilResuelto.Gerente);

        ConfigurarRepositorioConteos(1, 2, 3);
        ConfigurarParametrosIncentivoVacios();
        _mockZonificacionVentaRepositorio
            .Setup(z => z.ObtenerPorUsuarioAsync(idVendedor, idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ZonificacionVentaEntidad>
            {
                new() { Activo = true, IdLugar = Guid.NewGuid() }
            });
        _mockRepositorio
            .Setup(r => r.ContarVentasCompletadasConContratoAffinityPorLugaresYMesAsync(
                It.IsAny<Guid>(),
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<Guid?>()))
            .ReturnsAsync(48);
        _mockRepositorio
            .Setup(r => r.ContarVentasCompletadasConAffinityYPrimeraCuotaCubPagadaEnMesPorLugaresAsync(
                It.IsAny<Guid>(),
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(7);
        _mockRepositorio
            .Setup(r => r.ContarVentasCompletadasConAffinityYPrimeraCuotaCubPagadaEnMesPorVendedorAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);
        _mockRepositorio
            .Setup(r => r.ListarVentasConPrimeraCuotaCubPorRangoFechaVentaAsync(
                It.IsAny<Guid>(),
                It.IsAny<IReadOnlyCollection<Guid>?>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<Guid?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentasPrimeraCuotaCubPorMesLectura>());
        _mockRepositorio
            .Setup(r => r.ObtenerIdsVentasConNumeroCertificadoEnDocumentosActivosAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());

        var dto = await _sut.EjecutarAsync(
            idVendedor,
            idCompania,
            new[] { CodigosComponenteVentasMetricasConstantes.Gerente });

        Assert.Equal(CodigosComponenteVentasMetricasConstantes.Gerente, dto.Perfil);
        Assert.NotNull(dto.Gerente);
        Assert.Null(dto.Asesor);
        Assert.Equal(48, dto.Gerente!.VentasMensualesAgencia);
        Assert.Equal(7, dto.Gerente.VentasDigitalizadasCobradasAgencia);
        Assert.Equal(2, dto.Gerente.VentasDigitalizadasCobradasPropias);
        Assert.Equal(0, dto.Gerente.PuntosTotalesDigitalizadosCobrados);
        Assert.Equal(0, dto.Gerente.MetaPuntosTotalesDigitalizadosCobrados);
        Assert.Equal(1, dto.VentasDelDia);
        Assert.Equal(2, dto.VentasDeLaSemana);
        Assert.Equal(3, dto.VentasDelMes);
    }

    [Fact]
    public async Task EjecutarAsync_PerfilVendedor_DeberiaRetornarBloqueAsesor()
    {
        var idVendedor = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        _mockResolvedor
            .Setup(r => r.Resolver(It.IsAny<IReadOnlyList<string>>()))
            .Returns(MetricasVentasPerfilResuelto.Vendedor);

        ConfigurarRepositorioConteos(0, 0, 0);
        ConfigurarParametrosIncentivoVacios();
        _mockZonificacionVentaRepositorio
            .Setup(z => z.ObtenerPorUsuarioAsync(idVendedor, idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ZonificacionVentaEntidad>());
        _mockRepositorio
            .Setup(r => r.ContarVentasCompletadasConContratoAffinityPorVendedorYMesAsync(
                idCompania,
                idVendedor,
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(11);
        _mockRepositorio
            .Setup(r => r.ContarVentasCompletadasConAffinityYPrimeraCuotaCubPagadaEnMesPorVendedorAsync(
                idCompania,
                idVendedor,
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(4);
        _mockRepositorio
            .Setup(r => r.ListarVentasConPrimeraCuotaCubPorRangoFechaVentaAsync(
                idCompania,
                null,
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                idVendedor,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentasPrimeraCuotaCubPorMesLectura>());
        _mockRepositorio
            .Setup(r => r.ObtenerIdsVentasConNumeroCertificadoEnDocumentosActivosAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());

        var dto = await _sut.EjecutarAsync(
            idVendedor,
            idCompania,
            new[] { CodigosComponenteVentasMetricasConstantes.Vendedor });

        Assert.Equal(CodigosComponenteVentasMetricasConstantes.Vendedor, dto.Perfil);
        Assert.NotNull(dto.Asesor);
        Assert.Null(dto.Gerente);
        Assert.Equal(11, dto.Asesor!.VentasMensuales);
        Assert.Equal(4, dto.Asesor.VentasDigitalizadasCobradas);
        Assert.Equal(0, dto.Asesor.PuntosDigitalizadosCobrados);
        Assert.Equal(0, dto.Asesor.MetaPuntosDigitalizadosCobrados);
    }

    [Fact]
    public async Task EjecutarAsync_PerfilComisiona_DeberiaRetornarBloqueAsesorYPerfilComisiona()
    {
        var idVendedor = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        _mockResolvedor
            .Setup(r => r.Resolver(It.IsAny<IReadOnlyList<string>>()))
            .Returns(MetricasVentasPerfilResuelto.Comisiona);

        ConfigurarRepositorioConteos(0, 0, 0);
        ConfigurarParametrosIncentivoVacios();
        _mockZonificacionVentaRepositorio
            .Setup(z => z.ObtenerPorUsuarioAsync(idVendedor, idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ZonificacionVentaEntidad>());
        _mockRepositorio
            .Setup(r => r.ContarVentasCompletadasConContratoAffinityPorVendedorYMesAsync(
                idCompania,
                idVendedor,
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(11);
        _mockRepositorio
            .Setup(r => r.ContarVentasCompletadasConAffinityYPrimeraCuotaCubPagadaEnMesPorVendedorAsync(
                idCompania,
                idVendedor,
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(4);
        _mockRepositorio
            .Setup(r => r.ListarVentasConPrimeraCuotaCubPorRangoFechaVentaAsync(
                idCompania,
                null,
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                idVendedor,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentasPrimeraCuotaCubPorMesLectura>());
        _mockRepositorio
            .Setup(r => r.ObtenerIdsVentasConNumeroCertificadoEnDocumentosActivosAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());

        var dto = await _sut.EjecutarAsync(
            idVendedor,
            idCompania,
            new[] { CodigosComponenteVentasMetricasConstantes.Comisiona });

        Assert.Equal(CodigosComponenteVentasMetricasConstantes.Comisiona, dto.Perfil);
        Assert.NotNull(dto.Asesor);
        Assert.Null(dto.Gerente);
        Assert.Equal(11, dto.Asesor!.VentasMensuales);
        Assert.Equal(4, dto.Asesor.VentasDigitalizadasCobradas);
    }

    [Fact]
    public async Task EjecutarAsync_PerfilDesconocido_DeberiaRetornarSinBloquesExtendidos()
    {
        var idVendedor = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        _mockResolvedor
            .Setup(r => r.Resolver(It.IsAny<IReadOnlyList<string>>()))
            .Returns(MetricasVentasPerfilResuelto.Desconocido);

        ConfigurarRepositorioConteos(4, 5, 6);

        var dto = await _sut.EjecutarAsync(idVendedor, idCompania, Array.Empty<string>());

        Assert.Null(dto.Perfil);
        Assert.Null(dto.Asesor);
        Assert.Null(dto.Gerente);
        Assert.Equal(4, dto.VentasDelDia);
    }

    private void ConfigurarRepositorioConteos(int dia, int semana, int mes)
    {
        var llamada = 0;
        _mockRepositorio
            .Setup(r => r.ContarVentasCompletadasAsync(
                It.IsAny<Guid>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                llamada++;
                return llamada switch
                {
                    1 => dia,
                    2 => semana,
                    3 => mes,
                    _ => 0
                };
            });
    }

    private void ConfigurarParametrosIncentivoVacios()
    {
        _mockParametrizacion
            .Setup(p => p.ObtenerParametrosPorCodigoIncentivoAsync(
                It.IsAny<string>(),
                It.IsAny<Guid?>(),
                It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ParametroIncentivoDto>());
    }
}
