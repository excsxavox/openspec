using SaludSa.Compartido.Grpc.Clientes;

namespace SaludSa.Compartido.PruebasUnitarias.Grpc.Clientes;

/// <summary>
/// Pruebas para <see cref="CrearEstructuraCarpetasDigitalizacionResultadoGrpc"/>.
/// </summary>
public class CrearEstructuraCarpetasDigitalizacionResultadoGrpcPruebasUnitarias
{
    [Fact]
    public void Record_DeberiaConservarValores()
    {
        var creadas = new List<string> { "a/.estructura" };
        var existentes = new List<string> { "b/.estructura" };
        var r = new CrearEstructuraCarpetasDigitalizacionResultadoGrpc(
            true,
            "mensaje",
            "raiz_san",
            creadas,
            existentes);

        Assert.True(r.Exito);
        Assert.Equal("mensaje", r.Mensaje);
        Assert.Equal("raiz_san", r.NombreCarpetaRaizSanitizado);
        Assert.Same(creadas, r.RutasMarcadoresCreadas);
        Assert.Same(existentes, r.RutasMarcadoresExistentes);
    }
}
