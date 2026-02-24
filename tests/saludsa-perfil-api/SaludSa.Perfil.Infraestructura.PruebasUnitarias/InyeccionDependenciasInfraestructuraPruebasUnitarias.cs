using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Perfil.Core.Puertos;
using SaludSa.Perfil.Infraestructura;
using SaludSa.Perfil.Infraestructura.Repositorios;

namespace SaludSa.Perfil.Infraestructura.PruebasUnitarias;

/// <summary>
/// Pruebas unitarias para <see cref="SaludSa.Perfil.Infraestructura.InyeccionDependenciasInfraestructura"/>.
/// </summary>
public class InyeccionDependenciasInfraestructuraPruebasUnitarias
{
    [Fact]
    public void AgregarInfraestructuraPerfil_ConConfiguracionValida_DeberiaRegistrarServicios()
    {
        var services = new ServiceCollection();
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["gRPC:ServicioMenuUrl"] = "https://localhost:7060",
                ["KeyVault:PerfilConnectionSecret"] = "PerfilDatabase"
            })
            .Build();

        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault
            .Setup(x => x.ObtenerSecretoAsync(It.IsAny<string>()))
            .ReturnsAsync("Server=(localdb)\\MSSQLLocalDB;Database=PerfilDb;Trusted_Connection=True;");
        services.AddSingleton(mockKeyVault.Object);

        services.AgregarInfraestructuraPerfil(configuracion);

        Assert.Contains(services, x => x.ServiceType == typeof(IRepositorioUsuarioPerfil));
        Assert.Contains(services, x => x.ServiceType == typeof(IRepositorioPerfil));
        Assert.Contains(services, x => x.ServiceType == typeof(IServicioMenuExterno));
        Assert.Contains(services, x => x.ServiceType == typeof(IServicioPermisoExterno));
    }

    [Fact]
    public void AgregarInfraestructuraPerfil_SinUrlGrpc_DeberiaLanzarInvalidOperationException()
    {
        var services = new ServiceCollection();
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        var ex = Assert.Throws<InvalidOperationException>(() =>
            services.AgregarInfraestructuraPerfil(configuracion));

        Assert.Contains("ServicioMenuUrl", ex.Message);
    }
}
