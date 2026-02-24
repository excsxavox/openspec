using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ObtencionDatosAgenciaAsesorServicio"/>.
/// </summary>
public class ObtencionDatosAgenciaAsesorServicioPruebasUnitarias
{
    private readonly Mock<IServicioUsuarios> _mockServicioUsuarios;
    private readonly Mock<IInmuebleRepositorio> _mockInmuebleRepositorio;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ObtencionDatosAgenciaAsesorServicioPruebasUnitarias()
    {
        _mockServicioUsuarios = new Mock<IServicioUsuarios>();
        _mockInmuebleRepositorio = new Mock<IInmuebleRepositorio>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private static ObtencionDatosAgenciaAsesorServicio CrearSut(
        IServicioUsuarios servicioUsuarios,
        IInmuebleRepositorio inmuebleRepositorio,
        IServicioCatalogos servicioCatalogos,
        ILoggerPort logger)
    {
        return new ObtencionDatosAgenciaAsesorServicio(
            servicioUsuarios,
            inmuebleRepositorio,
            servicioCatalogos,
            logger);
    }

    private static Venta CrearVenta(
        Guid idVentas,
        Guid idCompania,
        Guid idLugar,
        string? usuarioCreacion = null)
    {
        var venta = new Venta
        {
            IdVentas = idVentas,
            IdCompania = idCompania,
            IdLugar = idLugar
        };
        if (usuarioCreacion != null)
        {
            var prop = typeof(Venta).BaseType!.GetProperty("UsuarioCreacion");
            prop!.SetValue(venta, usuarioCreacion);
        }
        return venta;
    }

    [Fact]
    public void Constructor_ConParametroNull_DeberiaLanzarArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosAgenciaAsesorServicio(null!, _mockInmuebleRepositorio.Object, _mockServicioCatalogos.Object, _mockLogger.Object));
        Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosAgenciaAsesorServicio(_mockServicioUsuarios.Object, null!, _mockServicioCatalogos.Object, _mockLogger.Object));
        Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosAgenciaAsesorServicio(_mockServicioUsuarios.Object, _mockInmuebleRepositorio.Object, null!, _mockLogger.Object));
        Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosAgenciaAsesorServicio(_mockServicioUsuarios.Object, _mockInmuebleRepositorio.Object, _mockServicioCatalogos.Object, null!));
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConIdLugarVacio_DeberiaRetornarCiudadNull()
    {
        var venta = CrearVenta(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty);
        var sut = CrearSut(_mockServicioUsuarios.Object, _mockInmuebleRepositorio.Object, _mockServicioCatalogos.Object, _mockLogger.Object);

        var (ciudad, nombreAsesor, tipoEstructura) = await sut.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Null(ciudad);
        _mockServicioUsuarios.Verify(s => s.ObtenerNombreLugarAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConDatosValidos_DeberiaRetornarTuplaConValores()
    {
        var idLugar = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idUsuario = Guid.NewGuid();
        var venta = CrearVenta(Guid.NewGuid(), idCompania, idLugar, idUsuario.ToString());
        _mockServicioUsuarios
            .Setup(s => s.ObtenerNombreLugarAsync(idLugar, idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Quito");
        _mockServicioUsuarios
            .Setup(s => s.ObtenerInformacionUsuariosAsync(It.IsAny<Guid[]>(), idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)>
            {
                { idUsuario, ("Asesor Test", "1234567890", "usuario.test") }
            });
        _mockInmuebleRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(venta.IdVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Inmueble?)null);
        var sut = CrearSut(_mockServicioUsuarios.Object, _mockInmuebleRepositorio.Object, _mockServicioCatalogos.Object, _mockLogger.Object);

        var (ciudad, nombreAsesor, tipoEstructura) = await sut.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Equal("Quito", ciudad);
        Assert.Equal("Asesor Test", nombreAsesor);
        Assert.Null(tipoEstructura);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_CuandoServicioUsuariosLanzaExcepcion_DeberiaRetornarNullYRegistrarError()
    {
        var idLugar = Guid.NewGuid();
        var venta = CrearVenta(Guid.NewGuid(), Guid.NewGuid(), idLugar);
        _mockServicioUsuarios
            .Setup(s => s.ObtenerNombreLugarAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error gRPC"));
        var sut = CrearSut(_mockServicioUsuarios.Object, _mockInmuebleRepositorio.Object, _mockServicioCatalogos.Object, _mockLogger.Object);

        var (ciudad, _, _) = await sut.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Null(ciudad);
        _mockLogger.Verify(l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()), Times.AtLeastOnce);
    }
}
