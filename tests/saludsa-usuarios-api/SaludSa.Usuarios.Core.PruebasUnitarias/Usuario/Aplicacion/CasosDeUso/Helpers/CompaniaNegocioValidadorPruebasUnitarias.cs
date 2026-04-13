using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso.Helpers;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="CompaniaNegocioValidador"/>.
/// </summary>
public class CompaniaNegocioValidadorPruebasUnitarias
{
    private readonly Mock<ICompaniaNegocioRepositorio> _mockRepositorio = new();

    [Fact]
    public async Task ObtenerIdTenantValidadoAsync_IdTenantVacio_LanzaArgumentException()
    {
        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            CompaniaNegocioValidador.ObtenerIdTenantValidadoAsync(_mockRepositorio.Object, Guid.Empty, default));

        Assert.Equal("idTenant", ex.ParamName);
        _mockRepositorio.Verify(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ObtenerIdTenantValidadoAsync_NegocioNoExiste_LanzaEntidadNoEncontradaException()
    {
        var idTenant = Guid.NewGuid();
        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompaniaNegocio?)null);

        await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            CompaniaNegocioValidador.ObtenerIdTenantValidadoAsync(_mockRepositorio.Object, idTenant, default));
    }

    [Fact]
    public async Task ObtenerIdTenantValidadoAsync_NegocioInactivo_LanzaValidacionDominioException()
    {
        var negocio = new CompaniaNegocio(
            Guid.NewGuid(),
            idCompaniaRelacionada: null,
            Guid.NewGuid(),
            codigoRol: "ROL",
            nombreRol: "Rol",
            usuarioAuditoria: "test");
        negocio.Desactivar("test");
        var idTenant = negocio.IdTenant;

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(negocio);

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            CompaniaNegocioValidador.ObtenerIdTenantValidadoAsync(_mockRepositorio.Object, idTenant, default));

        Assert.Contains("activa", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ObtenerIdTenantValidadoAsync_NegocioActivo_RetornaIdTenant()
    {
        var negocio = new CompaniaNegocio(
            Guid.NewGuid(),
            idCompaniaRelacionada: null,
            Guid.NewGuid(),
            codigoRol: "SPONSOR",
            nombreRol: "Sponsor",
            usuarioAuditoria: "test");
        var idTenant = negocio.IdTenant;

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(negocio);

        var resultado = await CompaniaNegocioValidador.ObtenerIdTenantValidadoAsync(
            _mockRepositorio.Object,
            idTenant,
            default);

        Assert.Equal(idTenant, resultado);
    }
}
