using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerNegociosPorRolCasoDeUso"/>.
/// </summary>
public class ObtenerNegociosPorRolCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ICompaniaNegocioRepositorio> _mockCompaniaNegocioRepositorio;
    private readonly ObtenerNegociosPorRolCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ObtenerNegociosPorRolCasoDeUsoPruebasUnitarias()
    {
        _mockCompaniaNegocioRepositorio = new Mock<ICompaniaNegocioRepositorio>();
        _casoDeUso = new ObtenerNegociosPorRolCasoDeUso(_mockCompaniaNegocioRepositorio.Object);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCodigoRolVacio_DeberiaLanzarArgumentException()
    {
        var idTenant = Guid.NewGuid();
        var negocio = new CompaniaNegocio(Guid.NewGuid(), null, Guid.NewGuid(), "SPONSOR", "Sponsor", "sistema");
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(negocio);
        var solicitud = new ListarNegociosPorRolSolicitud(
            IdCodigoRol: Guid.Empty,
            Page: 1,
            PageSize: 10,
            NombreCompania: null);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(idTenant, solicitud));

        Assert.Contains("código de rol", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConTenantNoEncontrado_DeberiaLanzarEntidadNoEncontradaException()
    {
        var idTenant = Guid.NewGuid();
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompaniaNegocio?)null);
        var solicitud = new ListarNegociosPorRolSolicitud(Guid.NewGuid(), 1, 10, null);

        await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            _casoDeUso.EjecutarAsync(idTenant, solicitud));
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarRespuestaPaginada()
    {
        var idTenant = Guid.NewGuid();
        var idCodigoRol = Guid.NewGuid();
        var negocio = new CompaniaNegocio(Guid.NewGuid(), null, idCodigoRol, "SPONSOR", "Sponsor", "sistema");
        var dto = new JerarquiaCompletaDto
        {
            IdTenant = Guid.NewGuid(),
            IdCompania = Guid.NewGuid(),
            IdCodigoRol = idCodigoRol,
            CodigoRol = "SPONSOR",
            NombreRol = "Sponsor",
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            RazonSocial = "Razón",
            TipoCompania = (int)TipoUsuario.Interno
        };
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(negocio);
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerJerarquiaPorRolConPaginacionAsync(It.IsAny<ObtenerNegociosPorRolOpciones>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<JerarquiaCompletaDto> { dto }, 1));
        var solicitud = new ListarNegociosPorRolSolicitud(idCodigoRol, 1, 10, null);

        var resultado = await _casoDeUso.EjecutarAsync(idTenant, solicitud);

        Assert.NotNull(resultado);
        Assert.Single(resultado.Negocios);
        Assert.Equal(1, resultado.TotalRegistros);
        Assert.Equal(1, resultado.NumeroPagina);
        Assert.Equal(10, resultado.TamanoPagina);
    }
}
