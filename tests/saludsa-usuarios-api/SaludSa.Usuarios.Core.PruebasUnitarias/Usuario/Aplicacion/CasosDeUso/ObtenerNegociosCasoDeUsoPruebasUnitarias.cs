using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerNegociosCasoDeUso"/>.
/// </summary>
public class ObtenerNegociosCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioJerarquiaCompania> _mockServicioJerarquiaCompania;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<ICompaniaNegocioRepositorio> _mockCompaniaNegocioRepositorio;
    private readonly ObtenerCompaniasJerarquicasCasoDeUso _obtenerCompaniasJerarquicasCasoDeUso;
    private readonly ObtenerNegociosCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ObtenerNegociosCasoDeUsoPruebasUnitarias()
    {
        _mockServicioJerarquiaCompania = new Mock<IServicioJerarquiaCompania>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockCompaniaNegocioRepositorio = new Mock<ICompaniaNegocioRepositorio>();
        _obtenerCompaniasJerarquicasCasoDeUso = new ObtenerCompaniasJerarquicasCasoDeUso(
            _mockServicioJerarquiaCompania.Object,
            _mockLogger.Object);
        _casoDeUso = new ObtenerNegociosCasoDeUso(
            _obtenerCompaniasJerarquicasCasoDeUso,
            _mockCompaniaNegocioRepositorio.Object);
    }

    [Fact]
    public async Task EjecutarAsync_ConTenantNoEncontrado_DeberiaLanzarEntidadNoEncontradaException()
    {
        var idTenant = Guid.NewGuid();
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompaniaNegocio?)null);

        await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            _casoDeUso.EjecutarAsync(idTenant));
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarNegociosFiltradosPorJerarquia()
    {
        var idTenant = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var negocio = new CompaniaNegocio(idCompania, null, Guid.NewGuid(), "SPONSOR", "Sponsor", "sistema");
        var compania = new Compania("COD", "Razón Social", TipoUsuario.Interno, "sistema");
        var companiaHoja = new CompaniaHoja(idCompania, "COD", "Razón Social");

        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(negocio);
        _mockServicioJerarquiaCompania
            .Setup(s => s.ConstruirJerarquiaAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(companiaHoja);
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerConFiltrosOpcionalesAsync(It.IsAny<Guid?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<(CompaniaNegocio Negocio, Compania Compania)> { (negocio, compania) });

        var resultado = await _casoDeUso.EjecutarAsync(idTenant);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal(negocio.IdTenant, resultado[0].IdTenant);
        Assert.Equal(compania.RazonSocial, resultado[0].RazonSocial);
    }
}
