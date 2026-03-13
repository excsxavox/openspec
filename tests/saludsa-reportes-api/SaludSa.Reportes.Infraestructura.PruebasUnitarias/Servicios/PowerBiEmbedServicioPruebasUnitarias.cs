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
    private static ILoggerPort CrearLogger() =>
        new Mock<ILoggerPort>().Object;

    private static PowerBiOpciones CrearOpciones(
        string apiUrl      = "https://api.powerbi.com/",
        string scope       = "https://analysis.windows.net/powerbi/api/.default",
        string tenantId    = "901d036d-69a0-48e1-b908-8fdc38f0030e",
        string clientId    = "e315ddb5-c729-47bb-b45a-16f1e3bb5fbc",
        string clientSecret = "secret",
        string workspaceId = "ae6f84f0-caf8-4b01-badc-013e045b4b1f",
        Dictionary<string, string>? reportes = null) =>
        new PowerBiOpciones
        {
            ApiUrl       = apiUrl,
            Scope        = scope,
            TenantId     = tenantId,
            ClientId     = clientId,
            ClientSecret = clientSecret,
            WorkspaceId  = workspaceId,
            Reportes     = reportes ?? new Dictionary<string, string>
            {
                ["adm_indicadores"] = "b2e2ea7a-8fbd-4860-b27a-9f9365eb55e1",
                ["grc_indicadores"] = "a9dfeb10-54ff-4ae7-8391-c5795f45903f",
                ["ven_indicadores"] = "9b469aad-8d53-49a1-bc07-edee2decb7d4"
            }
        };

    private static PowerBiEmbedServicio CrearServicio(PowerBiOpciones? opciones = null) =>
        new(CrearLogger(), opciones ?? CrearOpciones());

    // ─── Constructor ──────────────────────────────────────────────────────────

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new PowerBiEmbedServicio(null!, CrearOpciones()));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConOpcionesNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new PowerBiEmbedServicio(CrearLogger(), null!));

        Assert.Equal("opciones", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConApiUrlVacia_DeberiaLanzarInvalidOperationException()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            CrearServicio(CrearOpciones(apiUrl: "")));

        Assert.Contains("PowerBi:ApiUrl", ex.Message);
    }

    [Fact]
    public void Constructor_ConScopeVacio_DeberiaLanzarInvalidOperationException()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            CrearServicio(CrearOpciones(scope: "")));

        Assert.Contains("PowerBi:Scope", ex.Message);
    }

    [Fact]
    public void Constructor_ConTenantIdVacio_DeberiaLanzarInvalidOperationException()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            CrearServicio(CrearOpciones(tenantId: "")));

        Assert.Contains("TenantId", ex.Message);
    }

    [Fact]
    public void Constructor_ConClientIdVacio_DeberiaLanzarInvalidOperationException()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            CrearServicio(CrearOpciones(clientId: "")));

        Assert.Contains("ClientId", ex.Message);
    }

    [Fact]
    public void Constructor_ConClientSecretVacio_DeberiaLanzarInvalidOperationException()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            CrearServicio(CrearOpciones(clientSecret: "")));

        Assert.Contains("ClientSecret", ex.Message);
    }

    [Fact]
    public void Constructor_ConWorkspaceIdVacio_DeberiaLanzarInvalidOperationException()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            CrearServicio(CrearOpciones(workspaceId: "")));

        Assert.Contains("WorkspaceId", ex.Message);
    }

    [Fact]
    public void Constructor_ConDependenciasValidas_DeberiaInstanciarCorrectamente()
    {
        var servicio = CrearServicio();

        Assert.NotNull(servicio);
    }

    // ─── Validación de configuración (lanza antes de llamar a Power BI API) ───

    [Fact]
    public async Task ObtenerEmbedAsync_CuandoReporteKeyNoEstaConfigurado_DeberiaLanzarKeyNotFoundException()
    {
        var servicio = CrearServicio(CrearOpciones(reportes: new Dictionary<string, string>()));

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            servicio.ObtenerEmbedAsync("clave_inexistente"));

        Assert.Contains("clave_inexistente", ex.Message);
    }

    [Theory]
    [InlineData("adm_indicadores")]
    [InlineData("grc_indicadores")]
    [InlineData("ven_indicadores")]
    public async Task ObtenerEmbedAsync_ConClavesValidas_EncuentraElReporteEnConfiguracion(string clave)
    {
        // Solo verifica que la clave existe; falla al llamar a Power BI API (sin red en tests)
        var servicio = CrearServicio();

        // No debe lanzar KeyNotFoundException (el reporte existe), sino algún error de red/API
        var ex = await Assert.ThrowsAnyAsync<Exception>(() =>
            servicio.ObtenerEmbedAsync(clave));

        Assert.False(ex is KeyNotFoundException, "No debe fallar por clave no encontrada");
    }

    [Fact]
    public async Task ObtenerEmbedAsync_ConOpcionesPersonalizadas_UsaApiUrlDeOpciones()
    {
        var servicio = CrearServicio(CrearOpciones(apiUrl: "https://api.powerbi.com/"));

        // No debe lanzar excepción de configuración; fallará al llamar a Power BI API
        var ex = await Assert.ThrowsAnyAsync<Exception>(() =>
            servicio.ObtenerEmbedAsync("ven_indicadores"));

        Assert.False(ex is InvalidOperationException && ex.Message.Contains("ApiUrl"),
            "No debe fallar por ApiUrl vacío");
    }

    [Fact]
    public async Task ObtenerEmbedAsync_ConOpcionesPersonalizadas_UsaScopeDeOpciones()
    {
        var servicio = CrearServicio(
            CrearOpciones(scope: "https://analysis.windows.net/powerbi/api/.default"));

        // No debe lanzar excepción de configuración; fallará al llamar a Power BI API
        var ex = await Assert.ThrowsAnyAsync<Exception>(() =>
            servicio.ObtenerEmbedAsync("ven_indicadores"));

        Assert.False(ex is InvalidOperationException && ex.Message.Contains("Scope"),
            "No debe fallar por Scope vacío");
    }
}
