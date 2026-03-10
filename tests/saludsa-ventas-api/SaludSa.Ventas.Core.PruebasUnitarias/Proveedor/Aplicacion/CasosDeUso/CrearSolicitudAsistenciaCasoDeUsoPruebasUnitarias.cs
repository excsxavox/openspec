using Moq;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Proveedores.Aplicacion.CasosDeUso;
using Xunit;
using static SaludSa.Ventas.Core.Proveedores.Domain.Enum;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Proveedor.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="CrearSolicitudAsistenciaCasoDeUso"/>.
/// </summary>
public class CrearSolicitudAsistenciaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioCrearSolicitudAsistenciaCustomerSupport> _mockServicio;

    public CrearSolicitudAsistenciaCasoDeUsoPruebasUnitarias()
    {
        _mockServicio = new Mock<IServicioCrearSolicitudAsistenciaCustomerSupport>();
    }

    private CrearSolicitudAsistenciaCasoDeUso CrearCasoDeUso() =>
        new(_mockServicio.Object);

    #region Constructor

    [Fact]
    public void Constructor_ConServicioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearSolicitudAsistenciaCasoDeUso(null!));

        Assert.Equal("servicio", ex.ParamName);
    }

    #endregion

    #region EjecutarAsync

    [Fact]
    public async Task EjecutarAsync_ConTipoAsistenciaInvalido_DeberiaLanzarArgumentException()
    {
        var casoDeUso = CrearCasoDeUso();

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            casoDeUso.EjecutarAsync(1, (TipoAsistencia)99, 10, CancellationToken.None));

        Assert.Equal("requestTypeId", ex.ParamName);
        _mockServicio.Verify(
            x => x.CrearSolicitudAsistenciaAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConfirmarConsulta_DeberiaLlamarServicioConParametrosCorrectos()
    {
        var respuestaEsperada = new CrearSolicitudAsistenciaResponse
        {
            Status = true,
            Data = new CrearSolicitudAsistenciaData { CustomerServiceId = 123 }
        };
        _mockServicio
            .Setup(x => x.CrearSolicitudAsistenciaAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(100, TipoAsistencia.ConfirmarConsulta, 42, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.True(resultado.Status);
        _mockServicio.Verify(
            x => x.CrearSolicitudAsistenciaAsync(100, (int)TipoAsistencia.ConfirmarConsulta, 42, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConfirmarAsistencia_DeberiaLlamarServicioConParametrosCorrectos()
    {
        var respuestaEsperada = new CrearSolicitudAsistenciaResponse
        {
            Status = true,
            Data = new CrearSolicitudAsistenciaData { CustomerServiceId = 456 }
        };
        _mockServicio
            .Setup(x => x.CrearSolicitudAsistenciaAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(200, TipoAsistencia.ConfirmarAsistencia, 99, CancellationToken.None);

        Assert.NotNull(resultado);
        _mockServicio.Verify(
            x => x.CrearSolicitudAsistenciaAsync(200, (int)TipoAsistencia.ConfirmarAsistencia, 99, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoServicioRetornaNull_DeberiaRetornarNull()
    {
        _mockServicio
            .Setup(x => x.CrearSolicitudAsistenciaAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CrearSolicitudAsistenciaResponse?)null);
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(1, TipoAsistencia.ConfirmarConsulta, 1, CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoServicioLanzaExcepcion_DeberiaPropagar()
    {
        _mockServicio
            .Setup(x => x.CrearSolicitudAsistenciaAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de comunicacion gRPC"));
        var casoDeUso = CrearCasoDeUso();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            casoDeUso.EjecutarAsync(1, TipoAsistencia.ConfirmarConsulta, 1, CancellationToken.None));
    }

    #endregion
}
