using System.Reflection;
using Microsoft.Extensions.Configuration;
using Moq;
using SaludSa.ConexionExterna.Api.Grpc;
using SaludSa.ConexionExterna.Core.Aplicacion.Config;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.ConexionExterna.Api.PruebasUnitarias.Config;

/// <summary>
/// Pruebas unitarias para el configurador de opciones Servialamode (clase internal).
/// Se accede por reflexión para no modificar código de producción.
/// </summary>
public class ConfigureServialamodeClienteOptionsPruebasUnitarias
{
    private static Type ObtenerTipoConfigurador()
    {
        var asm = typeof(ConexionExternaServicioGrpc).Assembly;
        var tipo = asm.GetType("SaludSa.ConexionExterna.Api.Config.ConfigureServialamodeClienteOptions");
        if (tipo == null)
            throw new InvalidOperationException("No se encontró el tipo ConfigureServialamodeClienteOptions en el ensamblado Api.");
        return tipo;
    }

    [Fact]
    public void Constructor_ConKeyVaultNull_DeberiaLanzarArgumentNullException()
    {
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["KeyVault:ServialamodeBaseUrlSecret"] = "servialamo-endpoint-dependents"
            })
            .Build();
        var tipo = ObtenerTipoConfigurador();

        var ex = Assert.Throws<TargetInvocationException>(() =>
            Activator.CreateInstance(tipo, null, configuracion));

        Assert.IsType<ArgumentNullException>(ex.InnerException);
        Assert.Equal("keyVault", ((ArgumentNullException)ex.InnerException!).ParamName);
    }

    [Fact]
    public void Constructor_ConConfigurationNull_DeberiaLanzarArgumentNullException()
    {
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var tipo = ObtenerTipoConfigurador();

        var ex = Assert.Throws<TargetInvocationException>(() =>
            Activator.CreateInstance(tipo, mockKeyVault.Object, null!));

        Assert.IsType<ArgumentNullException>(ex.InnerException);
        Assert.Equal("configuration", ((ArgumentNullException)ex.InnerException!).ParamName);
    }

    [Fact]
    public void Configure_ConConfiguracionValida_DeberiaAsignarBaseUrlDesdeKeyVault()
    {
        const string urlEsperada = "https://servialamo.ejemplo.com/getFileName";
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault
            .Setup(x => x.ObtenerSecretoAsync("servialamo-endpoint-dependents"))
            .ReturnsAsync(urlEsperada);
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["KeyVault:ServialamodeBaseUrlSecret"] = "servialamo-endpoint-dependents"
            })
            .Build();
        var tipo = ObtenerTipoConfigurador();
        var configurador = Activator.CreateInstance(tipo, mockKeyVault.Object, configuracion);
        var opciones = new ServialamodeClienteOptions();

        tipo.GetMethod("Configure")!.Invoke(configurador, new object[] { opciones });

        Assert.Equal(urlEsperada, opciones.BaseUrl);
    }

    [Fact]
    public void Configure_SinClaveKeyVaultConfigurada_DeberiaLanzarInvalidOperationException()
    {
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();
        var tipo = ObtenerTipoConfigurador();
        var configurador = Activator.CreateInstance(tipo, mockKeyVault.Object, configuracion);
        var opciones = new ServialamodeClienteOptions();

        var ex = Assert.Throws<TargetInvocationException>(() =>
            tipo.GetMethod("Configure")!.Invoke(configurador, new object[] { opciones }));

        Assert.IsType<InvalidOperationException>(ex.InnerException);
        Assert.Contains("ServialamodeBaseUrlSecret", ex.InnerException!.Message);
    }

    [Fact]
    public void Configure_CuandoKeyVaultRetornaNull_DeberiaAsignarCadenaVacia()
    {
        string? secretoNulo = null;
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault
            .Setup(x => x.ObtenerSecretoAsync(It.IsAny<string>()))
            .ReturnsAsync(secretoNulo);
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["KeyVault:ServialamodeBaseUrlSecret"] = "servialamo-secret"
            })
            .Build();
        var tipo = ObtenerTipoConfigurador();
        var configurador = Activator.CreateInstance(tipo, mockKeyVault.Object, configuracion);
        var opciones = new ServialamodeClienteOptions();

        tipo.GetMethod("Configure")!.Invoke(configurador, new object[] { opciones });

        Assert.Equal(string.Empty, opciones.BaseUrl);
    }
}
