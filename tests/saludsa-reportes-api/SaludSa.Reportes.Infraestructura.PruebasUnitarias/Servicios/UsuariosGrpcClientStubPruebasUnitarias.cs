using Reportes.Infraestructura.Servicios;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="UsuariosGrpcClientStub"/>.
/// Verifica el comportamiento del stub cuando el cliente gRPC de Usuarios no está configurado.
/// </summary>
public class UsuariosGrpcClientStubPruebasUnitarias
{
    private readonly UsuariosGrpcClientStub _stub = new();

    #region Comportamiento de retorno (valores fijos)

    [Fact]
    public async Task ObtenerIdAffinityPorCompaniaAsync_DeberiaRetornarNoEncontrado()
    {
        var resultado = await _stub.ObtenerIdAffinityPorCompaniaAsync(Guid.NewGuid());

        Assert.Null(resultado.IdAffinity);
        Assert.False(resultado.Encontrado);
        Assert.Null(resultado.NombreCompania);
        Assert.Null(resultado.LogoUrl);
        Assert.Null(resultado.NombreCarpetaBlob);
        Assert.Null(resultado.IdTenant);
    }

    [Fact]
    public async Task ObtenerLogoUrlPorIdAffinityAsync_DeberiaRetornarNoEncontrado()
    {
        var resultado = await _stub.ObtenerLogoUrlPorIdAffinityAsync(1);

        Assert.False(resultado.Encontrado);
        Assert.Null(resultado.NombreCompania);
        Assert.Null(resultado.LogoUrl);
        Assert.Null(resultado.IdTenant);
    }

    [Fact]
    public async Task ObtenerNombreLugarPorIdAffinityAsync_DeberiaRetornarNull()
    {
        var resultado = await _stub.ObtenerNombreLugarPorIdAffinityAsync(1);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerNombreZonaPorIdAffinityAsync_DeberiaRetornarNull()
    {
        var resultado = await _stub.ObtenerNombreZonaPorIdAffinityAsync(1);

        Assert.Null(resultado);
    }

    #endregion

    #region Métodos que lanzan NotSupportedException

    [Fact]
    public async Task ObtenerLugarPorIdAsync_DeberiaLanzarNotSupportedException()
    {
        var ex = await Assert.ThrowsAsync<NotSupportedException>(() =>
            _stub.ObtenerLugarPorIdAsync(Guid.NewGuid()));

        Assert.Contains("Cliente gRPC Usuarios no configurado", ex.Message);
        Assert.Contains("lugar por ID", ex.Message);
    }

    [Fact]
    public async Task ObtenerZonaPorIdAsync_DeberiaLanzarNotSupportedException()
    {
        var ex = await Assert.ThrowsAsync<NotSupportedException>(() =>
            _stub.ObtenerZonaPorIdAsync(Guid.NewGuid()));

        Assert.Contains("Cliente gRPC Usuarios no configurado", ex.Message);
        Assert.Contains("zona por ID", ex.Message);
    }

    [Fact]
    public async Task ObtenerContextoZonaUsuarioAsync_DeberiaLanzarNotSupportedException()
    {
        var ex = await Assert.ThrowsAsync<NotSupportedException>(() =>
            _stub.ObtenerContextoZonaUsuarioAsync(Guid.NewGuid()));

        Assert.Contains("Cliente gRPC Usuarios no configurado", ex.Message);
        Assert.Contains("contexto de zona del usuario", ex.Message);
    }

    #endregion
}
