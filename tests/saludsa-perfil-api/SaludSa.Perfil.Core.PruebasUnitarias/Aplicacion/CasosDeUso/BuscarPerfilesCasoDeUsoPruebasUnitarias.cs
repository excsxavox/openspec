using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Perfil.Core.Aplicacion.CasosDeUso;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Puertos;

namespace SaludSa.Perfil.Core.PruebasUnitarias.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="BuscarPerfilesCasoDeUso"/>.
/// </summary>
public class BuscarPerfilesCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IRepositorioPerfil> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;
    private readonly BuscarPerfilesCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de la clase de pruebas.
    /// </summary>
    public BuscarPerfilesCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IRepositorioPerfil>();
        _mockLoggerEventGrid = new Mock<ILoggerPort>();
        _casoDeUso = new BuscarPerfilesCasoDeUso(
            _mockRepositorio.Object,
            _mockLoggerEventGrid.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var excepcion = Assert.Throws<ArgumentNullException>(() =>
            new BuscarPerfilesCasoDeUso(null!, _mockLoggerEventGrid.Object));

        Assert.Equal("repositorio", excepcion.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var excepcion = Assert.Throws<ArgumentNullException>(() =>
            new BuscarPerfilesCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", excepcion.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var datos = new List<PerfilItemDto>
        {
            new(Guid.NewGuid(), "ADM", "Administrador", "Perfil admin", true, Guid.NewGuid(), 1)
        };

        _mockRepositorio
            .Setup(x => x.BuscarPerfilesAsync(
                null, null, null, 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, 1));

        var resultado = await _casoDeUso.EjecutarAsync(
            pagina: 1,
            tamanoPagina: 10,
            cancellationToken: CancellationToken.None);

        Assert.True(resultado.EsPaginada);
        Assert.Equal(1, resultado.TotalRegistros);
        Assert.Single(resultado.Datos);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarRespuestaSinPaginacion()
    {
        var datos = new List<PerfilItemDto>
        {
            new(Guid.NewGuid(), "USR", "Usuario", null, true, Guid.NewGuid(), null),
            new(Guid.NewGuid(), "VTA", "Ventas", null, false, Guid.NewGuid(), null)
        };

        _mockRepositorio
            .Setup(x => x.BuscarTodosLosPerfilesAsync(
                null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var resultado = await _casoDeUso.EjecutarAsync(cancellationToken: CancellationToken.None);

        Assert.False(resultado.EsPaginada);
        Assert.Equal(2, resultado.Datos.Count);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionEnRepositorio_DeberiaLanzarErrorOperacionExceptionYLoguear()
    {
        var excepcionBase = new InvalidOperationException("fallo");

        _mockRepositorio
            .Setup(x => x.BuscarTodosLosPerfilesAsync(
                null, null, null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcionBase);

        var excepcion = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(cancellationToken: CancellationToken.None));

        Assert.Equal("Error al buscar perfiles del sistema", excepcion.Message);
        Assert.Equal(excepcionBase, excepcion.InnerException);
        _mockLoggerEventGrid.Verify(
            x => x.Error("Error al buscar perfiles", excepcionBase),
            Times.Once);
    }
}
