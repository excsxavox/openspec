using Moq;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Digitalizacion.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerIdContratoAffinityPorIdVentaCasoDeUso"/>.
/// </summary>
public class ObtenerIdContratoAffinityPorIdVentaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _mockVentaRepositorio = new();

    /// <summary>
    /// El constructor rechaza repositorio nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConVentaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerIdContratoAffinityPorIdVentaCasoDeUso(null!));
        Assert.Equal("ventaRepositorio", ex.ParamName);
    }

    /// <summary>
    /// Si no hay venta, la respuesta lleva contrato nulo.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinVenta_DeberiaRetornarIdContratoAffinityNull()
    {
        var idVenta = Guid.NewGuid();
        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Venta?)null);

        var caso = new ObtenerIdContratoAffinityPorIdVentaCasoDeUso(_mockVentaRepositorio.Object);
        var respuesta = await caso.EjecutarAsync(idVenta);

        Assert.Null(respuesta.IdContratoAffinity);
    }

    /// <summary>
    /// Si la venta existe, se expone su <c>IdContratoAffinity</c>.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConVenta_DeberiaRetornarIdContratoAffinity()
    {
        var idVenta = Guid.NewGuid();
        var venta = new Venta { IdVentas = idVenta, IdContratoAffinity = 42L };
        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);

        var caso = new ObtenerIdContratoAffinityPorIdVentaCasoDeUso(_mockVentaRepositorio.Object);
        var respuesta = await caso.EjecutarAsync(idVenta);

        Assert.Equal(42L, respuesta.IdContratoAffinity);
    }
}
