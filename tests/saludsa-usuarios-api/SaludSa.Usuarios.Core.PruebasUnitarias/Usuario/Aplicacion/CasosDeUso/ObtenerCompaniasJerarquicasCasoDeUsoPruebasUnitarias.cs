using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerCompaniasJerarquicasCasoDeUso"/>.
/// </summary>
public class ObtenerCompaniasJerarquicasCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioJerarquiaCompania> _mockServicioJerarquiaCompania;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerCompaniasJerarquicasCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ObtenerCompaniasJerarquicasCasoDeUsoPruebasUnitarias()
    {
        _mockServicioJerarquiaCompania = new Mock<IServicioJerarquiaCompania>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerCompaniasJerarquicasCasoDeUso(
            _mockServicioJerarquiaCompania.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConServicioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerCompaniasJerarquicasCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("servicioJerarquiaCompania", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerCompaniasJerarquicasCasoDeUso(_mockServicioJerarquiaCompania.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaRaizVacio_DeberiaLanzarArgumentException()
    {
        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(Guid.Empty));

        Assert.Equal("idCompaniaRaiz", ex.ParamName);
        Assert.Contains("tenant", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarListaCompanias()
    {
        var idTenant = Guid.NewGuid();
        var companiaHoja = new CompaniaHoja(Guid.NewGuid(), "COD", "Razón Social");
        _mockServicioJerarquiaCompania
            .Setup(s => s.ConstruirJerarquiaAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(companiaHoja);

        var resultado = await _casoDeUso.EjecutarAsync(idTenant);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal(companiaHoja.IdCompania, resultado[0].IdCompania);
        Assert.Equal(companiaHoja.CodigoCompania, resultado[0].CodigoCompania);
        Assert.Equal(companiaHoja.RazonSocial, resultado[0].RazonSocial);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelServicio_DeberiaLoguearYLanzarErrorOperacionException()
    {
        var idTenant = Guid.NewGuid();
        _mockServicioJerarquiaCompania
            .Setup(s => s.ConstruirJerarquiaAsync(idTenant, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error servicio"));

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(idTenant));

        Assert.Contains("jerarquía de compañías", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
