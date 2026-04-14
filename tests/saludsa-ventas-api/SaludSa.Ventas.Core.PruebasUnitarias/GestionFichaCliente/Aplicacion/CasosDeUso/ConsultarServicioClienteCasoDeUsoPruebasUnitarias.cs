using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.GestionFichaCliente.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarServicioClienteCasoDeUso"/>.
/// </summary>
public class ConsultarServicioClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioClienteRepositorio> _mockRepositorio = new();

    /// <summary>
    /// El constructor rechaza repositorio nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarServicioClienteCasoDeUso(null!));
        Assert.Equal("repositorio", ex.ParamName);
    }

    /// <summary>
    /// Delegación correcta al repositorio con los mismos argumentos de la solicitud.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_DeberiaRetornarRespuestaDelRepositorio()
    {
        var idCliente = Guid.NewGuid();
        var esperada = new ServiciosAsistenciaClienteResponse { Status = true };
        _mockRepositorio
            .Setup(r => r.ConsultarAsync(
                idCliente,
                "CED-1",
                "COMP-9",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(esperada);

        var caso = new ConsultarServicioClienteCasoDeUso(_mockRepositorio.Object);
        var request = new ConsultarServicioClienteRequest(idCliente, "CED-1", "COMP-9");
        var resultado = await caso.EjecutarAsync(request);

        Assert.True(resultado.Status);
    }

    /// <summary>
    /// Cualquier fallo del repositorio se envuelve en <see cref="ErrorOperacionException"/>.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConExcepcionRepositorio_DeberiaLanzarErrorOperacionException()
    {
        var interna = new InvalidOperationException("timeout");
        _mockRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<Guid?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(interna);

        var caso = new ConsultarServicioClienteCasoDeUso(_mockRepositorio.Object);
        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            caso.EjecutarAsync(new ConsultarServicioClienteRequest(Guid.NewGuid())));

        Assert.Same(interna, ex.InnerException);
    }
}
