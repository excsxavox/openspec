using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.GestionFichaCliente.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarControlCalidadClienteCasoDeUso"/>.
/// </summary>
public class ConsultarControlCalidadClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IControlCalidadClienteRepositorio> _mockRepositorio = new();

    /// <summary>
    /// El constructor rechaza repositorio nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarControlCalidadClienteCasoDeUso(null!));
        Assert.Equal("repositorio", ex.ParamName);
    }

    /// <summary>
    /// Cuando el repositorio responde correctamente, se devuelve la lista en la respuesta.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConDatos_DeberiaRetornarControles()
    {
        var idCliente = Guid.NewGuid();
        var lista = new List<ControlCalidadClienteDto>
        {
            new(Guid.NewGuid(), idCliente, "Desc", "OK", DateTime.UtcNow.Date)
        };
        _mockRepositorio
            .Setup(r => r.ConsultarPorIdClienteAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lista);

        var caso = new ConsultarControlCalidadClienteCasoDeUso(_mockRepositorio.Object);
        var respuesta = await caso.EjecutarAsync(new ConsultarControlCalidadClienteRequest(idCliente));

        Assert.Single(respuesta.Controles);
        Assert.Equal("OK", respuesta.Controles[0].Estado);
    }

    /// <summary>
    /// Cualquier fallo del repositorio se envuelve en <see cref="ErrorOperacionException"/>.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConExcepcionRepositorio_DeberiaLanzarErrorOperacionException()
    {
        var idCliente = Guid.NewGuid();
        var interna = new InvalidOperationException("error");
        _mockRepositorio
            .Setup(r => r.ConsultarPorIdClienteAsync(idCliente, It.IsAny<CancellationToken>()))
            .ThrowsAsync(interna);

        var caso = new ConsultarControlCalidadClienteCasoDeUso(_mockRepositorio.Object);
        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            caso.EjecutarAsync(new ConsultarControlCalidadClienteRequest(idCliente)));

        Assert.Same(interna, ex.InnerException);
    }
}
