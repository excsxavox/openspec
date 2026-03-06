using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Menu.Infraestructura;
using SaludSa.Menu.Infraestructura.Persistencia;

namespace SaludSa.Menu.Infraestructura.PruebasUnitarias;

/// <summary>
/// Pruebas unitarias para <see cref="InyeccionDependenciasInfraestructura"/>.
/// </summary>
public class InyeccionDependenciasInfraestructuraPruebasUnitarias
{
    [Fact]
    public void AgregarInfraestructuraMenu_ConConfiguracionYKeyVault_RegistraServiciosYNoLanza()
    {
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ReturnsAsync("Server=(localdb)\\mssqllocaldb;Database=MenuTest_DoNotCreate;Trusted_Connection=True;TrustServerCertificate=True;");

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Auditoria:ServicioOrigen"] = "SaludSa.Menu.Api.Tests"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(config);
        services.AddSingleton(mockKeyVault.Object);
        services.AddSingleton<IHttpContextAccessor>(new HttpContextAccessor());
        services.AddScoped<IAuditoriaPort>(_ => Mock.Of<IAuditoriaPort>());

        var result = services.AgregarInfraestructuraMenu(config);

        Assert.NotNull(result);
        Assert.Same(services, result);

        using var provider = services.BuildServiceProvider();
        var contexto = provider.GetRequiredService<MenuContextoDb>();
        Assert.NotNull(contexto);
    }
}
