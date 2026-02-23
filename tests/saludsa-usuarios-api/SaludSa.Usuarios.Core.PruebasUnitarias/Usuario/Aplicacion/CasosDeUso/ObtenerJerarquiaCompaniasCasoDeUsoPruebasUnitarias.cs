using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerJerarquiaCompaniasCasoDeUso"/>.
/// </summary>
public class ObtenerJerarquiaCompaniasCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioJerarquiaCompania> _mockServicioJerarquiaCompania;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<ICompaniaNegocioRepositorio> _mockCompaniaNegocioRepositorio;
    private readonly ObtenerCompaniasJerarquicasCasoDeUso _obtenerCompaniasJerarquicasCasoDeUso;
    private readonly ObtenerJerarquiaCompaniasCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ObtenerJerarquiaCompaniasCasoDeUsoPruebasUnitarias()
    {
        _mockServicioJerarquiaCompania = new Mock<IServicioJerarquiaCompania>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockCompaniaNegocioRepositorio = new Mock<ICompaniaNegocioRepositorio>();
        _obtenerCompaniasJerarquicasCasoDeUso = new ObtenerCompaniasJerarquicasCasoDeUso(
            _mockServicioJerarquiaCompania.Object,
            _mockLogger.Object);
        _casoDeUso = new ObtenerJerarquiaCompaniasCasoDeUso(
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
    public async Task EjecutarAsync_ConTenantInactivo_DeberiaLanzarValidacionDominioException()
    {
        var idTenant = Guid.NewGuid();
        var negocio = CrearCompaniaNegocioActivo();
        negocio.Desactivar("sistema");
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(negocio);

        await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(idTenant));
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarListaCompanias()
    {
        var idTenant = Guid.NewGuid();
        var negocio = CrearCompaniaNegocioActivo();
        var companiaHoja = new CompaniaHoja(Guid.NewGuid(), "COD", "Razón Social");
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(negocio);
        _mockServicioJerarquiaCompania
            .Setup(s => s.ConstruirJerarquiaAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(companiaHoja);

        var resultado = await _casoDeUso.EjecutarAsync(idTenant);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal(companiaHoja.IdCompania, resultado[0].IdCompania);
        Assert.Equal(companiaHoja.RazonSocial, resultado[0].RazonSocial);
    }

    private static CompaniaNegocio CrearCompaniaNegocioActivo()
    {
        var idCompania = Guid.NewGuid();
        var idCodigoRol = Guid.NewGuid();
        return new CompaniaNegocio(
            idCompania,
            null,
            idCodigoRol,
            "SPONSOR",
            "Sponsor",
            "sistema");
    }
}
