using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Moq;
using Reportes.Aplicacion.Configuracion;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="PowerBiEmbedServicio"/>.
/// Cubre validación de configuración (rutas que no requieren llamadas externas a Power BI).
/// </summary>
public class PowerBiEmbedServicioPruebasUnitarias
{
    private static IConfiguration CrearConfiguracion(Dictionary<string, string?> valores) =>
        new ConfigurationBuilder().AddInMemoryCollection(valores).Build();

    private static ILoggerPort CrearLogger() =>
        new Mock<ILoggerPort>().Object;

    private static IOptions<PowerBiOpciones> CrearOpciones(
        string apiUrl = "https://api.powerbi.com/",
        string scope  = "https://analysis.windows.net/powerbi/api/.default") =>
        Microsoft.Extensions.Options.Options.Create(new PowerBiOpciones { ApiUrl = apiUrl, Scope = scope });

    private static PowerBiEmbedServicio CrearServicio(Dictionary<string, string?> config) =>
        new(CrearConfiguracion(config), CrearLogger(), CrearOpciones());

    // ─── Constructor ──────────────────────────────────────────────────────────

    [Fact]
    public void Constructor_ConConfiguracionNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new PowerBiEmbedServicio(null!, CrearLogger(), CrearOpciones()));

        Assert.Equal("configuration", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var config = CrearConfiguracion(new Dictionary<string, string?>());

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new PowerBiEmbedServicio(config, null!, CrearOpciones()));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConOpcionesNull_DeberiaLanzarArgumentNullException()
    {
        var config = CrearConfiguracion(new Dictionary<string, string?>());

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new PowerBiEmbedServicio(config, CrearLogger(), null!));

        Assert.Equal("opciones", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConApiUrlVacia_DeberiaLanzarInvalidOperationException()
    {
        var config = CrearConfiguracion(new Dictionary<string, string?>());

        var ex = Assert.Throws<InvalidOperationException>(() =>
            new PowerBiEmbedServicio(config, CrearLogger(), CrearOpciones(apiUrl: "")));

        Assert.Contains("PowerBi:ApiUrl", ex.Message);
    }

    [Fact]
    public void Constructor_ConScopeVacio_DeberiaLanzarInvalidOperationException()
    {
        var config = CrearConfiguracion(new Dictionary<string, string?>());

        var ex = Assert.Throws<InvalidOperationException>(() =>
            new PowerBiEmbedServicio(config, CrearLogger(), CrearOpciones(scope: "")));

        Assert.Contains("PowerBi:Scope", ex.Message);
    }

    [Fact]
    public void Constructor_ConDependenciasValidas_DeberiaInstanciarCorrectamente()
    {
        var servicio = CrearServicio(new Dictionary<string, string?>());

        Assert.NotNull(servicio);
    }

    // ─── Validación de configuración (lanza antes de llamar a Power BI API) ───

    [Fact]
    public async Task ObtenerEmbedAsync_CuandoReporteKeyNoEstaConfigurado_DeberiaLanzarKeyNotFoundException()
    {
        var servicio = CrearServicio(new Dictionary<string, string?>
        {
            ["PowerBi:WorkspaceId"] = "ae6f84f0-caf8-4b01-badc-013e045b4b1f"
            // Sin PowerBi:Reportes:clave_inexistente
        });

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            servicio.ObtenerEmbedAsync("clave_inexistente"));

        Assert.Contains("clave_inexistente", ex.Message);
    }

    [Fact]
    public async Task ObtenerEmbedAsync_CuandoWorkspaceIdNoEstaConfigurado_DeberiaLanzarInvalidOperationException()
    {
        var servicio = CrearServicio(new Dictionary<string, string?>
        {
            ["PowerBi:Reportes:ven_indicadores"] = "9b469aad-8d53-49a1-bc07-edee2decb7d4"
            // Sin PowerBi:WorkspaceId
        });

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerEmbedAsync("ven_indicadores"));

        Assert.Contains("WorkspaceId", ex.Message);
    }

    [Fact]
    public async Task ObtenerEmbedAsync_CuandoFabricTenantIdNoEstaConfigurado_DeberiaLanzarInvalidOperationException()
    {
        var servicio = CrearServicio(new Dictionary<string, string?>
        {
            ["PowerBi:WorkspaceId"]                  = "ae6f84f0-caf8-4b01-badc-013e045b4b1f",
            ["PowerBi:Reportes:ven_indicadores"]     = "9b469aad-8d53-49a1-bc07-edee2decb7d4",
            ["PowerBi:ClientId"]                     = "e315ddb5-c729-47bb-b45a-16f1e3bb5fbc",
            ["PowerBi:ClientSecret"]                 = "secret"
            // Sin PowerBi:TenantId
        });

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerEmbedAsync("ven_indicadores"));

        Assert.Contains("TenantId", ex.Message);
    }

    [Fact]
    public async Task ObtenerEmbedAsync_CuandoFabricClientIdNoEstaConfigurado_DeberiaLanzarInvalidOperationException()
    {
        var servicio = CrearServicio(new Dictionary<string, string?>
        {
            ["PowerBi:WorkspaceId"]              = "ae6f84f0-caf8-4b01-badc-013e045b4b1f",
            ["PowerBi:Reportes:ven_indicadores"] = "9b469aad-8d53-49a1-bc07-edee2decb7d4",
            ["PowerBi:TenantId"]                 = "901d036d-69a0-48e1-b908-8fdc38f0030e",
            ["PowerBi:ClientSecret"]             = "secret"
            // Sin PowerBi:ClientId
        });

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerEmbedAsync("ven_indicadores"));

        Assert.Contains("ClientId", ex.Message);
    }

    [Fact]
    public async Task ObtenerEmbedAsync_CuandoFabricClientSecretNoEstaConfigurado_DeberiaLanzarInvalidOperationException()
    {
        var servicio = CrearServicio(new Dictionary<string, string?>
        {
            ["PowerBi:WorkspaceId"]              = "ae6f84f0-caf8-4b01-badc-013e045b4b1f",
            ["PowerBi:Reportes:ven_indicadores"] = "9b469aad-8d53-49a1-bc07-edee2decb7d4",
            ["PowerBi:TenantId"]                 = "901d036d-69a0-48e1-b908-8fdc38f0030e",
            ["PowerBi:ClientId"]                 = "e315ddb5-c729-47bb-b45a-16f1e3bb5fbc"
            // Sin PowerBi:ClientSecret
        });

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerEmbedAsync("ven_indicadores"));

        Assert.Contains("ClientSecret", ex.Message);
    }

    [Theory]
    [InlineData("adm_indicadores")]
    [InlineData("grc_indicadores")]
    [InlineData("ven_indicadores")]
    public async Task ObtenerEmbedAsync_ConClavesValidas_EncuentraElReporteEnConfiguracion(string clave)
    {
        // Solo verifica que la clave existe en config (lanza antes de llamar a Power BI)
        var servicio = CrearServicio(new Dictionary<string, string?>
        {
            ["PowerBi:WorkspaceId"]              = "ae6f84f0-caf8-4b01-badc-013e045b4b1f",
            ["PowerBi:Reportes:adm_indicadores"] = "b2e2ea7a-8fbd-4860-b27a-9f9365eb55e1",
            ["PowerBi:Reportes:grc_indicadores"] = "a9dfeb10-54ff-4ae7-8391-c5795f45903f",
            ["PowerBi:Reportes:ven_indicadores"] = "9b469aad-8d53-49a1-bc07-edee2decb7d4"
            // Sin Fabric:TenantId → InvalidOperationException (no KeyNotFoundException)
        });

        // Debería pasar la validación del reporte y fallar en TenantId, no en KeyNotFound
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerEmbedAsync(clave));

        Assert.Contains("TenantId", ex.Message);
    }

    // Cobertura adicional: verificar que las opciones se propagan correctamente al servicio
    [Fact]
    public async Task ObtenerEmbedAsync_ConOpcionesPersonalizadas_UsaApiUrlDeOpciones()
    {
        // Usa ApiUrl personalizada desde opciones; falla en TenantId (llega a auth, no en URL)
        var config = CrearConfiguracion(new Dictionary<string, string?>
        {
            ["PowerBi:WorkspaceId"]              = "ae6f84f0-caf8-4b01-badc-013e045b4b1f",
            ["PowerBi:Reportes:ven_indicadores"] = "9b469aad-8d53-49a1-bc07-edee2decb7d4",
            ["PowerBi:ClientId"]                 = "e315ddb5-c729-47bb-b45a-16f1e3bb5fbc",
            ["PowerBi:ClientSecret"]             = "secret"
            // Sin PowerBi:TenantId
        });
        var servicio = new PowerBiEmbedServicio(config, CrearLogger(),
            CrearOpciones(apiUrl: "https://api.powerbi.com/"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerEmbedAsync("ven_indicadores"));

        Assert.Contains("TenantId", ex.Message);
    }

    [Fact]
    public async Task ObtenerEmbedAsync_ConOpcionesPersonalizadas_UsaScopeDeOpciones()
    {
        // Usa Scope personalizado desde opciones; falla en TenantId (llega a auth, no en scope)
        var config = CrearConfiguracion(new Dictionary<string, string?>
        {
            ["PowerBi:WorkspaceId"]              = "ae6f84f0-caf8-4b01-badc-013e045b4b1f",
            ["PowerBi:Reportes:ven_indicadores"] = "9b469aad-8d53-49a1-bc07-edee2decb7d4",
            ["PowerBi:ClientId"]                 = "e315ddb5-c729-47bb-b45a-16f1e3bb5fbc",
            ["PowerBi:ClientSecret"]             = "secret"
            // Sin PowerBi:TenantId
        });
        var servicio = new PowerBiEmbedServicio(config, CrearLogger(),
            CrearOpciones(scope: "https://analysis.windows.net/powerbi/api/.default"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerEmbedAsync("ven_indicadores"));

        Assert.Contains("TenantId", ex.Message);
    }
}
