using Moq;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Digitalizacion.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerNombreArchivoPorIdVentaCasoDeUso"/>.
/// </summary>
public class ObtenerNombreArchivoPorIdVentaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _mockVentaRepositorio = new();
    private readonly Mock<IObtenerNombreArchivoDigitalizacionServicio> _mockServicioNombre = new();

    private ObtenerNombreArchivoPorIdVentaCasoDeUso CrearCasoDeUso() =>
        new(_mockVentaRepositorio.Object, _mockServicioNombre.Object);

    /// <summary>
    /// El constructor valida dependencias nulas.
    /// </summary>
    [Fact]
    public void Constructor_ConVentaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerNombreArchivoPorIdVentaCasoDeUso(null!, _mockServicioNombre.Object));
        Assert.Equal("ventaRepositorio", ex.ParamName);
    }

    /// <summary>
    /// El constructor valida servicio nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConServicioNombreNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerNombreArchivoPorIdVentaCasoDeUso(_mockVentaRepositorio.Object, null!));
        Assert.Equal("obtenerNombreArchivoDigitalizacionServicio", ex.ParamName);
    }

    /// <summary>
    /// Sin venta no se llama al servicio externo.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinVenta_DeberiaRetornarNombreNull()
    {
        var idVenta = Guid.NewGuid();
        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Venta?)null);

        var respuesta = await CrearCasoDeUso().EjecutarAsync(idVenta);

        Assert.Null(respuesta.NombreArchivo);
        _mockServicioNombre.Verify(
            s => s.ObtenerNombreArchivoAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// Sin <c>IdContratoAffinity</c> no se consulta Conexión Externa.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinIdContratoAffinity_DeberiaRetornarNombreNull()
    {
        var idVenta = Guid.NewGuid();
        var venta = new Venta { IdVentas = idVenta, IdContratoAffinity = null };
        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);

        var respuesta = await CrearCasoDeUso().EjecutarAsync(idVenta);

        Assert.Null(respuesta.NombreArchivo);
        _mockServicioNombre.Verify(
            s => s.ObtenerNombreArchivoAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// Valor de contrato fuera de rango <c>int</c> no se envía al servicio gRPC.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConIdContratoAffinityFueraDeRangoInt_DeberiaRetornarNombreNull()
    {
        var idVenta = Guid.NewGuid();
        var venta = new Venta { IdVentas = idVenta, IdContratoAffinity = (long)int.MaxValue + 1 };
        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);

        var respuesta = await CrearCasoDeUso().EjecutarAsync(idVenta);

        Assert.Null(respuesta.NombreArchivo);
        _mockServicioNombre.Verify(
            s => s.ObtenerNombreArchivoAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// Con identificador válido se delega al servicio y se devuelve el nombre.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConIdValido_DeberiaRetornarNombreDelServicio()
    {
        var idVenta = Guid.NewGuid();
        var venta = new Venta { IdVentas = idVenta, IdContratoAffinity = 100 };
        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);
        _mockServicioNombre
            .Setup(s => s.ObtenerNombreArchivoAsync(100, It.IsAny<CancellationToken>()))
            .ReturnsAsync("certificado.pdf");

        var respuesta = await CrearCasoDeUso().EjecutarAsync(idVenta);

        Assert.Equal("certificado.pdf", respuesta.NombreArchivo);
    }
}
