using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.GestionFichaCliente.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarCancelacionesClienteCasoDeUso"/>.
/// </summary>
public class ConsultarCancelacionesClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ICancelacionesClienteRepositorio> _mockRepositorio = new();

    /// <summary>
    /// El constructor rechaza repositorio nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarCancelacionesClienteCasoDeUso(null!));
        Assert.Equal("repositorio", ex.ParamName);
    }

    /// <summary>
    /// Cuando el repositorio responde correctamente, se devuelve la lista en la respuesta.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConDatos_DeberiaRetornarCancelaciones()
    {
        var idCliente = Guid.NewGuid();
        var lista = new List<CancelacionClienteDto>
        {
            new(Guid.NewGuid(), idCliente, "P1", "Motivo", DateTime.UtcNow.Date)
        };
        _mockRepositorio
            .Setup(r => r.ConsultarPorIdClienteAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lista);

        var caso = new ConsultarCancelacionesClienteCasoDeUso(_mockRepositorio.Object);
        var respuesta = await caso.EjecutarAsync(new ConsultarCancelacionesClienteRequest(idCliente));

        Assert.Single(respuesta.Cancelaciones);
        Assert.Equal("P1", respuesta.Cancelaciones[0].NumeroPoliza);
    }

    /// <summary>
    /// Cualquier fallo del repositorio se envuelve en <see cref="ErrorOperacionException"/>.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConExcepcionRepositorio_DeberiaLanzarErrorOperacionException()
    {
        var idCliente = Guid.NewGuid();
        var interna = new InvalidOperationException("fallo db");
        _mockRepositorio
            .Setup(r => r.ConsultarPorIdClienteAsync(idCliente, It.IsAny<CancellationToken>()))
            .ThrowsAsync(interna);

        var caso = new ConsultarCancelacionesClienteCasoDeUso(_mockRepositorio.Object);
        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            caso.EjecutarAsync(new ConsultarCancelacionesClienteRequest(idCliente)));

        Assert.Same(interna, ex.InnerException);
    }
}
