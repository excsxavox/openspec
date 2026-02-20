using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Infraestructura.Servicios.Helpers;
using DatosClienteInfraestructura = SaludSa.Ventas.Infraestructura.Servicios.Datos.DatosCliente;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Infraestructura.Servicios.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="DatosClienteMapperHelper"/>.
/// </summary>
public class DatosClienteMapperHelperPruebasUnitarias
{
    [Fact]
    public void MapearAClienteInfraestructura_ConDatosCompletos_DeberiaMapearCorrectamente()
    {
        var datosCore = new DatosCliente
        {
            Nombres = "Juan",
            Apellidos = "Pérez",
            NombresCompletos = "Juan Pérez",
            NumeroIdentificacion = "1234567890",
            TipoIdentificacion = "CED",
            TipoIdentificacion2 = "CEDULA",
            FechaNacimiento = new DateTime(1990, 1, 1)
        };

        var resultado = DatosClienteMapperHelper.MapearAClienteInfraestructura(datosCore);

        Assert.Equal(datosCore.Nombres, resultado.Nombres);
        Assert.Equal(datosCore.Apellidos, resultado.Apellidos);
        Assert.Equal(datosCore.NombresCompletos, resultado.NombresCompletos);
        Assert.Equal(datosCore.NumeroIdentificacion, resultado.NumeroIdentificacion);
        Assert.Equal(datosCore.TipoIdentificacion, resultado.TipoIdentificacion);
        Assert.Equal(datosCore.TipoIdentificacion2, resultado.TipoIdentificacion2);
        Assert.Equal(datosCore.FechaNacimiento, resultado.FechaNacimiento);
    }

    [Fact]
    public void MapearAClienteInfraestructura_ConDatosCoreNull_DeberiaLanzarArgumentNullException()
    {
        DatosCliente? datosCore = null;

        Assert.Throws<ArgumentNullException>(() => 
            DatosClienteMapperHelper.MapearAClienteInfraestructura(datosCore!));
    }

    [Fact]
    public void MapearAClienteCore_ConDatosCompletos_DeberiaMapearCorrectamente()
    {
        var datosInfraestructura = new DatosClienteInfraestructura
        {
            Nombres = "Juan",
            Apellidos = "Pérez",
            NombresCompletos = "Juan Pérez",
            NumeroIdentificacion = "1234567890",
            TipoIdentificacion = "CED",
            TipoIdentificacion2 = "CEDULA",
            FechaNacimiento = new DateTime(1990, 1, 1)
        };

        var resultado = DatosClienteMapperHelper.MapearAClienteCore(datosInfraestructura);

        Assert.Equal(datosInfraestructura.Nombres, resultado.Nombres);
        Assert.Equal(datosInfraestructura.Apellidos, resultado.Apellidos);
        Assert.Equal(datosInfraestructura.NombresCompletos, resultado.NombresCompletos);
        Assert.Equal(datosInfraestructura.NumeroIdentificacion, resultado.NumeroIdentificacion);
        Assert.Equal(datosInfraestructura.TipoIdentificacion, resultado.TipoIdentificacion);
        Assert.Equal(datosInfraestructura.TipoIdentificacion2, resultado.TipoIdentificacion2);
        Assert.Equal(datosInfraestructura.FechaNacimiento, resultado.FechaNacimiento);
    }

    [Fact]
    public void MapearAClienteCore_ConDatosInfraestructuraNull_DeberiaLanzarArgumentNullException()
    {
        DatosClienteInfraestructura? datosInfraestructura = null;

        Assert.Throws<ArgumentNullException>(() => 
            DatosClienteMapperHelper.MapearAClienteCore(datosInfraestructura!));
    }

    [Fact]
    public void MapearAClienteInfraestructura_ConValoresNull_DeberiaMapearNullsCorrectamente()
    {
        var datosCore = new DatosCliente
        {
            Nombres = null,
            Apellidos = null,
            NombresCompletos = null,
            NumeroIdentificacion = null,
            TipoIdentificacion = null,
            TipoIdentificacion2 = null,
            FechaNacimiento = null
        };

        var resultado = DatosClienteMapperHelper.MapearAClienteInfraestructura(datosCore);

        Assert.Null(resultado.Nombres);
        Assert.Null(resultado.Apellidos);
        Assert.Null(resultado.NombresCompletos);
        Assert.Null(resultado.NumeroIdentificacion);
        Assert.Null(resultado.TipoIdentificacion);
        Assert.Null(resultado.TipoIdentificacion2);
        Assert.Null(resultado.FechaNacimiento);
    }
}
