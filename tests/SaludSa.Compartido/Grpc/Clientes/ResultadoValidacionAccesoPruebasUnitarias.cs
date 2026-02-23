using SaludSa.Compartido.Grpc.Clientes;

namespace SaludSa.Compartido.PruebasUnitarias.Grpc.Clientes;

/// <summary>
/// Pruebas unitarias para <see cref="ResultadoValidacionAcceso"/>.
/// </summary>
public class ResultadoValidacionAccesoPruebasUnitarias
{
    [Fact]
    public void Permitido_PorDefecto_DeberiaSerFalse()
    {
        var resultado = new ResultadoValidacionAcceso();
        Assert.False(resultado.Permitido);
    }

    [Fact]
    public void Permitido_AsignadoTrue_DeberiaPersistir()
    {
        var resultado = new ResultadoValidacionAcceso { Permitido = true };
        Assert.True(resultado.Permitido);
    }

    [Fact]
    public void Mensaje_PorDefecto_DeberiaSerCadenaVacia()
    {
        var resultado = new ResultadoValidacionAcceso();
        Assert.Equal(string.Empty, resultado.Mensaje);
    }

    [Fact]
    public void Mensaje_Asignado_DeberiaPersistir()
    {
        const string mensaje = "Acceso denegado";
        var resultado = new ResultadoValidacionAcceso { Mensaje = mensaje };
        Assert.Equal(mensaje, resultado.Mensaje);
    }

    [Fact]
    public void CodigoError_PorDefecto_DeberiaSerCadenaVacia()
    {
        var resultado = new ResultadoValidacionAcceso();
        Assert.Equal(string.Empty, resultado.CodigoError);
    }

    [Fact]
    public void CodigoError_Asignado_DeberiaPersistir()
    {
        const string codigo = "ERR_403";
        var resultado = new ResultadoValidacionAcceso { CodigoError = codigo };
        Assert.Equal(codigo, resultado.CodigoError);
    }

    [Fact]
    public void IdUsuario_PorDefecto_DeberiaSerNull()
    {
        var resultado = new ResultadoValidacionAcceso();
        Assert.Null(resultado.IdUsuario);
    }

    [Fact]
    public void IdUsuario_Asignado_DeberiaPersistir()
    {
        var id = Guid.NewGuid();
        var resultado = new ResultadoValidacionAcceso { IdUsuario = id };
        Assert.Equal(id, resultado.IdUsuario);
    }

    [Fact]
    public void TodasLasPropiedades_Asignadas_DeberianPersistir()
    {
        var idUsuario = Guid.NewGuid();
        var resultado = new ResultadoValidacionAcceso
        {
            Permitido = true,
            Mensaje = "OK",
            CodigoError = "0",
            IdUsuario = idUsuario
        };

        Assert.True(resultado.Permitido);
        Assert.Equal("OK", resultado.Mensaje);
        Assert.Equal("0", resultado.CodigoError);
        Assert.Equal(idUsuario, resultado.IdUsuario);
    }
}
