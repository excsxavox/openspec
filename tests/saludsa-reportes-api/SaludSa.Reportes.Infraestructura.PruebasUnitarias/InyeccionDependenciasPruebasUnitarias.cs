using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reportes.Infraestructura;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias;

/// <summary>
/// Pruebas unitarias para <see cref="InyeccionDependencias"/>.
/// Verifica que el método de registro de servicios se ejecute correctamente sin lanzar excepciones.
/// </summary>
public class InyeccionDependenciasPruebasUnitarias
{
    [Fact]
    public void AgregarInfraestructura_ConConfiguracionVacia_NoDebeLanzarYRetornaMismaColeccion()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        var resultado = services.AgregarInfraestructura(configuration);

        Assert.NotNull(resultado);
        Assert.Same(services, resultado);
    }

    [Fact]
    public void AgregarInfraestructura_ConConnectionStringReportesDescargas_NoDebeLanzar()
    {
        var services = new ServiceCollection();
        var dict = new Dictionary<string, string?>
        {
            ["ConnectionStrings:ReportesDescargasDatabase"] = "Server=localhost;Database=TestReportes;Integrated Security=true;TrustServerCertificate=true"
        };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(dict)
            .Build();

        var resultado = services.AgregarInfraestructura(configuration);

        Assert.NotNull(resultado);
        Assert.Same(services, resultado);
    }

    [Fact]
    public void AgregarInfraestructura_ConKeyVaultSecretNombre_NoDebeLanzar()
    {
        var services = new ServiceCollection();
        var dict = new Dictionary<string, string?>
        {
            ["KeyVault:ReportesDescargasConnectionSecret"] = "reportes-descargas-connection"
        };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(dict)
            .Build();

        var resultado = services.AgregarInfraestructura(configuration);

        Assert.NotNull(resultado);
        Assert.Same(services, resultado);
    }

    [Fact]
    public void AgregarInfraestructura_ConSeccionPowerBi_NoDebeLanzar()
    {
        var services = new ServiceCollection();
        var dict = new Dictionary<string, string?>
        {
            ["PowerBi:WorkspaceId"] = "test-workspace-id",
            ["PowerBi:ReporteId"] = "test-report-id"
        };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(dict)
            .Build();

        var resultado = services.AgregarInfraestructura(configuration);

        Assert.NotNull(resultado);
        Assert.Same(services, resultado);
    }
}
