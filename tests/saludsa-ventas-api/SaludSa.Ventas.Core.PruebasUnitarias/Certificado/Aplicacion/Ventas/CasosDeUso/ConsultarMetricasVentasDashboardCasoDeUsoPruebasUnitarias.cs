using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Constantes;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas del caso de uso del dashboard de métricas de ventas.
/// </summary>
public class ConsultarMetricasVentasDashboardCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IResolvedorPerfilMetricasVentas> _mockResolvedor;
    private readonly ConsultarMetricasVentasCasoDeUso _consultarBase;
    private readonly ConsultarMetricasVentasDashboardCasoDeUso _sut;

    public ConsultarMetricasVentasDashboardCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IVentaRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockResolvedor = new Mock<IResolvedorPerfilMetricasVentas>();
        _consultarBase = new ConsultarMetricasVentasCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
        _sut = new ConsultarMetricasVentasDashboardCasoDeUso(
            _consultarBase,
            _mockResolvedor.Object,
            _mockLogger.Object);
    }

    [Fact]
    public async Task EjecutarAsync_PerfilGerente_DeberiaRetornarBloqueGerente()
    {
        var id = Guid.NewGuid();
        _mockResolvedor
            .Setup(r => r.Resolver(It.IsAny<IReadOnlyList<string>>()))
            .Returns(MetricasVentasPerfilResuelto.Gerente);

        ConfigurarRepositorioConteos(1, 2, 3);

        var dto = await _sut.EjecutarAsync(id, new[] { CodigosComponenteVentasMetricasConstantes.Gerente });

        Assert.Equal(CodigosComponenteVentasMetricasConstantes.Gerente, dto.Perfil);
        Assert.NotNull(dto.Gerente);
        Assert.Null(dto.Asesor);
        Assert.Equal(48, dto.Gerente!.VentasMensualesAgencia);
        Assert.Equal(1, dto.VentasDelDia);
        Assert.Equal(2, dto.VentasDeLaSemana);
        Assert.Equal(3, dto.VentasDelMes);
    }

    [Fact]
    public async Task EjecutarAsync_PerfilVendedor_DeberiaRetornarBloqueAsesor()
    {
        var id = Guid.NewGuid();
        _mockResolvedor
            .Setup(r => r.Resolver(It.IsAny<IReadOnlyList<string>>()))
            .Returns(MetricasVentasPerfilResuelto.Vendedor);

        ConfigurarRepositorioConteos(0, 0, 0);

        var dto = await _sut.EjecutarAsync(id, new[] { CodigosComponenteVentasMetricasConstantes.Vendedor });

        Assert.Equal(CodigosComponenteVentasMetricasConstantes.Vendedor, dto.Perfil);
        Assert.NotNull(dto.Asesor);
        Assert.Null(dto.Gerente);
        Assert.Equal(5, dto.Asesor!.VentasMensuales);
    }

    [Fact]
    public async Task EjecutarAsync_PerfilComisiona_DeberiaRetornarBloqueAsesorYPerfilComisiona()
    {
        var id = Guid.NewGuid();
        _mockResolvedor
            .Setup(r => r.Resolver(It.IsAny<IReadOnlyList<string>>()))
            .Returns(MetricasVentasPerfilResuelto.Comisiona);

        ConfigurarRepositorioConteos(0, 0, 0);

        var dto = await _sut.EjecutarAsync(id, new[] { CodigosComponenteVentasMetricasConstantes.Comisiona });

        Assert.Equal(CodigosComponenteVentasMetricasConstantes.Comisiona, dto.Perfil);
        Assert.NotNull(dto.Asesor);
        Assert.Null(dto.Gerente);
        Assert.Equal(5, dto.Asesor!.VentasMensuales);
    }

    [Fact]
    public async Task EjecutarAsync_PerfilDesconocido_DeberiaRetornarSinBloquesExtendidos()
    {
        var id = Guid.NewGuid();
        _mockResolvedor
            .Setup(r => r.Resolver(It.IsAny<IReadOnlyList<string>>()))
            .Returns(MetricasVentasPerfilResuelto.Desconocido);

        ConfigurarRepositorioConteos(4, 5, 6);

        var dto = await _sut.EjecutarAsync(id, Array.Empty<string>());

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
}
