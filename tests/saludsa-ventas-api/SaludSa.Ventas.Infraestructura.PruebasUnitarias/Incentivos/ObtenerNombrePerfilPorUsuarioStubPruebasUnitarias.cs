using SaludSa.Ventas.Infraestructura.Incentivos;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Incentivos;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerNombrePerfilPorUsuarioStub"/>.
/// </summary>
public class ObtenerNombrePerfilPorUsuarioStubPruebasUnitarias
{
    private readonly ObtenerNombrePerfilPorUsuarioStub _stub = new();

    [Fact]
    public async Task ObtenerNombrePerfilAsync_CualquierUsuario_DeberiaRetornarNull()
    {
        var idUsuario = Guid.NewGuid();
        var resultado = await _stub.ObtenerNombrePerfilAsync(idUsuario, CancellationToken.None);
        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerNombrePerfilAsync_ConCancelacion_DeberiaRetornarNullSinLanzar()
    {
        var cts = new CancellationTokenSource();
        cts.Cancel();
        var resultado = await _stub.ObtenerNombrePerfilAsync(Guid.NewGuid(), cts.Token);
        Assert.Null(resultado);
    }
}
