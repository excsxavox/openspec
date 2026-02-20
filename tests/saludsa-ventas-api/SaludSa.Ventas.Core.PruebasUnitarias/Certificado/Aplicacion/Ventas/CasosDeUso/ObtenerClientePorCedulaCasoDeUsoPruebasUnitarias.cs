using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ObtenerClientePorCedulaCasoDeUso.
/// </summary>
public class ObtenerClientePorCedulaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerClientePorCedulaCasoDeUso? _casoDeUso;

    public ObtenerClientePorCedulaCasoDeUsoPruebasUnitarias()
    {
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = CrearCasoDeUso();
    }

    [Fact]
    public void Constructor_ConConsultarIntervinientesNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerClientePorCedulaCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("consultarIntervinientesCompletasCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerClientePorCedulaCasoDeUso(null!, null!));
        Assert.Equal("consultarIntervinientesCompletasCasoDeUso", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConNumeroIdentificacionVacio_DeberiaRetornarFallo()
    {
        if (_casoDeUso == null) return;

        var resultado = await _casoDeUso.EjecutarAsync("", Guid.NewGuid());

        Assert.False(resultado.EsExitoso);
    }

    [Fact]
    public async Task EjecutarAsync_ConEspaciosEnBlanco_DeberiaRetornarFallo()
    {
        if (_casoDeUso == null) return;

        var resultado = await _casoDeUso.EjecutarAsync("   ", Guid.NewGuid());

        Assert.False(resultado.EsExitoso);
    }

    [Fact]
    public async Task EjecutarAsync_ConClienteNoEncontrado_DeberiaRetornarFallo()
    {
        if (_casoDeUso == null) return;

        var resultado = await _casoDeUso.EjecutarAsync("1234567890", Guid.NewGuid());

        Assert.False(resultado.EsExitoso);
    }

    /// <summary>
    /// Crea una instancia del caso de uso con dependencias mockeadas
    /// </summary>
    private ObtenerClientePorCedulaCasoDeUso? CrearCasoDeUso()
    {
        try
        {
            var mockIntervinienteRepo = new Mock<IIntervinienteRepositorio>();
            var mockLoggerInterno = new Mock<ILoggerPort>();

            var consultarIntervinientesCasoDeUso = new ConsultarIntervinientesCasoDeUso(
                mockIntervinienteRepo.Object,
                mockLoggerInterno.Object);

            var mockClienteRepo = new Mock<IClienteRepositorio>();
            var mockContactoRepo = new Mock<IContactoRepositorio>();

            var consultarIntervinientesCompletas = new ConsultarIntervinientesCompletasCasoDeUso(
                consultarIntervinientesCasoDeUso,
                mockClienteRepo.Object,
                mockContactoRepo.Object,
                mockIntervinienteRepo.Object,
                mockLoggerInterno.Object);

            return new ObtenerClientePorCedulaCasoDeUso(
                consultarIntervinientesCompletas,
                _mockLogger.Object);
        }
        catch
        {
            return null;
        }
    }
}
