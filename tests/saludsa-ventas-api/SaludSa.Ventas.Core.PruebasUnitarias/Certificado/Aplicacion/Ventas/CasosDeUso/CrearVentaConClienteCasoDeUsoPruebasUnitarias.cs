using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para CrearVentaConClienteCasoDeUso.
/// Caso de uso complejo con orquestación de contratante, titular, facturación y venta.
/// </summary>
public class CrearVentaConClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ProcesadorClienteHelper> _mockProcesadorCliente;
    private readonly Mock<CreadorVentaCompletaHelper> _mockCreadorVentaCompleta;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IContactoRepositorio> _mockContactoRepositorio;

    public CrearVentaConClienteCasoDeUsoPruebasUnitarias()
    {
        _mockProcesadorCliente = new Mock<ProcesadorClienteHelper>();
        _mockCreadorVentaCompleta = new Mock<CreadorVentaCompletaHelper>();
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockContactoRepositorio = new Mock<IContactoRepositorio>();
    }

    [Fact]
    public void Constructor_ConProcesadorClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearVentaConClienteCasoDeUso(
                null!, _mockCreadorVentaCompleta.Object, _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object, _mockContactoRepositorio.Object));
        Assert.Equal("procesadorCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCreadorVentaCompletaNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearVentaConClienteCasoDeUso(
                _mockProcesadorCliente.Object, null!, _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object, _mockContactoRepositorio.Object));
        Assert.Equal("creadorVentaCompleta", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearVentaConClienteCasoDeUso(
                _mockProcesadorCliente.Object, _mockCreadorVentaCompleta.Object, null!,
                _mockClienteRepositorio.Object, _mockContactoRepositorio.Object));
        Assert.Equal("intervinienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearVentaConClienteCasoDeUso(
                _mockProcesadorCliente.Object, _mockCreadorVentaCompleta.Object, _mockIntervinienteRepositorio.Object,
                null!, _mockContactoRepositorio.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConContactoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearVentaConClienteCasoDeUso(
                _mockProcesadorCliente.Object, _mockCreadorVentaCompleta.Object, _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object, null!));
        Assert.Equal("contactoRepositorio", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_SinContratanteNiEmpresa_DeberiaRetornarFallo()
    {
        var casoDeUso = new CrearVentaConClienteCasoDeUso(
            _mockProcesadorCliente.Object, _mockCreadorVentaCompleta.Object,
            _mockIntervinienteRepositorio.Object, _mockClienteRepositorio.Object,
            _mockContactoRepositorio.Object);

        var request = new CrearVentaConClienteRequest
        {
            Contratante = null,
            Empresa = null,
            Titular = null,
            Facturacion = null,
            Venta = null
        };

        var resultado = await casoDeUso.EjecutarAsync(request, Guid.NewGuid(), "test", CancellationToken.None);

        Assert.True(resultado.EsFallido);
    }
}
