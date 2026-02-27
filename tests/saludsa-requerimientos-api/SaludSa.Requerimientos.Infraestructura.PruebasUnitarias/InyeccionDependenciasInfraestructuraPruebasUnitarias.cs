using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Requerimientos.Core.Puertos;
using SaludSa.Requerimientos.Infraestructura;
using SaludSa.Requerimientos.Infraestructura.Repositorios;

namespace SaludSa.Requerimientos.Infraestructura.PruebasUnitarias;

/// <summary>
/// Pruebas unitarias para <see cref="InyeccionDependenciasInfraestructura"/>.
/// Verifica que los servicios de infraestructura se registren correctamente.
/// </summary>
public class InyeccionDependenciasInfraestructuraPruebasUnitarias
{
    [Fact]
    public void AgregarInfraestructuraRequerimientos_ConConfiguracionValida_DeberiaRegistrarServicios()
    {
        var servicios = new ServiceCollection();
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["KeyVault:RequerimientosConnectionSecret"] = "RequerimientosDatabase",
                ["gRPC:UsuariosUrl"] = "https://localhost:5007",
                ["gRPC:ConexionExternaUrl"] = "https://localhost:7012"
            })
            .Build();

        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault
            .Setup(x => x.ObtenerSecretoAsync(It.IsAny<string>()))
            .ReturnsAsync("Server=(localdb)\\MSSQLLocalDB;Database=RequerimientosDb;Trusted_Connection=True;");
        servicios.AddSingleton(mockKeyVault.Object);

        servicios.AgregarInfraestructuraRequerimientos(configuracion);

        Assert.Contains(servicios, x => x.ServiceType == typeof(IRepositorioSolicitud));
        Assert.Contains(servicios, x => x.ServiceType == typeof(IObtencionDatosEmpresaServicio));
        Assert.Contains(servicios, x => x.ImplementationType == typeof(RepositorioSolicitud));
    }

    [Fact]
    public void AgregarInfraestructuraRequerimientos_DeberiaRetornarMismaColeccionParaEncadenamiento()
    {
        var servicios = new ServiceCollection();
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["gRPC:UsuariosUrl"] = "https://localhost:5007",
                ["gRPC:ConexionExternaUrl"] = "https://localhost:7012"
            })
            .Build();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault.Setup(x => x.ObtenerSecretoAsync(It.IsAny<string>())).ReturnsAsync("Data Source=test;");
        servicios.AddSingleton(mockKeyVault.Object);

        var resultado = servicios.AgregarInfraestructuraRequerimientos(configuracion);

        Assert.Same(servicios, resultado);
    }

    [Fact]
    public void AgregarInfraestructuraRequerimientos_SinUrlGrpcUsuarios_DeberiaLanzarInvalidOperationException()
    {
        var servicios = new ServiceCollection();
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["gRPC:ConexionExternaUrl"] = "https://localhost:7012"
            })
            .Build();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault.Setup(x => x.ObtenerSecretoAsync(It.IsAny<string>())).ReturnsAsync("Data Source=test;");
        servicios.AddSingleton(mockKeyVault.Object);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            servicios.AgregarInfraestructuraRequerimientos(configuracion));

        Assert.Contains("UsuariosUrl", ex.Message);
    }

    [Fact]
    public void AgregarInfraestructuraRequerimientos_SinUrlGrpcConexionExterna_DeberiaLanzarInvalidOperationException()
    {
        var servicios = new ServiceCollection();
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["gRPC:UsuariosUrl"] = "https://localhost:5007"
            })
            .Build();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault.Setup(x => x.ObtenerSecretoAsync(It.IsAny<string>())).ReturnsAsync("Data Source=test;");
        servicios.AddSingleton(mockKeyVault.Object);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            servicios.AgregarInfraestructuraRequerimientos(configuracion));

        Assert.Contains("ConexionExternaUrl", ex.Message);
    }
}
