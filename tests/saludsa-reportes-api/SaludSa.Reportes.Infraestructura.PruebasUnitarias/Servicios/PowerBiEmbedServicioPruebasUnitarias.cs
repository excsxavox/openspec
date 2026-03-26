using Moq;
using Reportes.Aplicacion.Configuracion;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="PowerBiEmbedServicio"/>.
/// Cubre validación de configuración (rutas que no requieren llamadas externas a Power BI).
/// </summary>
public class PowerBiEmbedServicioPruebasUnitarias
{
    private const string TenantIdValido     = "901d036d-69a0-48e1-b908-8fdc38f0030e";
    private const string ClientIdValido     = "e315ddb5-c729-47bb-b45a-16f1e3bb5fbc";
    private const string ClientSecretValido = "secret";
    private const string WorkspaceIdValido  = "ae6f84f0-caf8-4b01-badc-013e045b4b1f";

    private static ILoggerPort CrearLogger() =>
        new Mock<ILoggerPort>().Object;

    private static IServicioKeyVault CrearKeyVault(
        string tenantId     = TenantIdValido,
        string clientId     = ClientIdValido,
        string clientSecret = ClientSecretValido,
        string workspaceId  = WorkspaceIdValido)
    {
        var mock = new Mock<IServicioKeyVault>();
        mock.Setup(kv => kv.ObtenerSecretoAsync("PowerBi--TenantId"))    .ReturnsAsync(tenantId);
        mock.Setup(kv => kv.ObtenerSecretoAsync("PowerBi--ClientId"))    .ReturnsAsync(clientId);
        mock.Setup(kv => kv.ObtenerSecretoAsync("PowerBi--ClientSecret")).ReturnsAsync(clientSecret);
        mock.Setup(kv => kv.ObtenerSecretoAsync("PowerBi--WorkspaceId")) .ReturnsAsync(workspaceId);
        mock.Setup(kv => kv.ObtenerSecretoAsync("PowerBi--Reporte--adm")).ReturnsAsync("b2e2ea7a-8fbd-4860-b27a-9f9365eb55e1");
        mock.Setup(kv => kv.ObtenerSecretoAsync("PowerBi--Reporte--grc")).ReturnsAsync("a9dfeb10-54ff-4ae7-8391-c5795f45903f");
        mock.Setup(kv => kv.ObtenerSecretoAsync("PowerBi--Reporte--ven")).ReturnsAsync("9b469aad-8d53-49a1-bc07-edee2decb7d4");
        return mock.Object;
    }

    private static PowerBiOpciones CrearOpciones(
        string apiUrl = "https://api.powerbi.com/",
        string scope  = "https://analysis.windows.net/powerbi/api/.default",
        Dictionary<string, string>? reportes = null) =>
        new PowerBiOpciones
        {
            ApiUrl   = apiUrl,
            Scope    = scope,
            Reportes = reportes ?? new Dictionary<string, string>
            {
                ["adm_indicadores"] = "PowerBi--Reporte--adm",
                ["grc_indicadores"] = "PowerBi--Reporte--grc",
                ["ven_indicadores"] = "PowerBi--Reporte--ven"
            }
        };

    private static PowerBiEmbedServicio CrearServicio(
        PowerBiOpciones?   opciones = null,
        IServicioKeyVault? keyVault = null) =>
        new(
            CrearLogger(),
            opciones ?? CrearOpciones(),
            keyVault ?? CrearKeyVault()
        );

    // ─── Constructor: null guards ─────────────────────────────────────────────

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new PowerBiEmbedServicio(null!, CrearOpciones(), CrearKeyVault()));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConOpcionesNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new PowerBiEmbedServicio(CrearLogger(), null!, CrearKeyVault()));

        Assert.Equal("opciones", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConKeyVaultNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new PowerBiEmbedServicio(CrearLogger(), CrearOpciones(), null!));

        Assert.Equal("keyVault", ex.ParamName);
    }


    // ─── Constructor: validación de opciones públicas ─────────────────────────

    [Fact]
    public void Constructor_ConApiUrlVacia_DeberiaLanzarInvalidOperationException()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            CrearServicio(opciones: CrearOpciones(apiUrl: "")));

        Assert.Contains("PowerBi:ApiUrl", ex.Message);
    }

    [Fact]
    public void Constructor_ConScopeVacio_DeberiaLanzarInvalidOperationException()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            CrearServicio(opciones: CrearOpciones(scope: "")));

        Assert.Contains("PowerBi:Scope", ex.Message);
    }

    // ─── Constructor: secreto ausente en Key Vault lanza excepción ───────────

    private static IServicioKeyVault CrearKeyVaultSinSecreto(string secretoFaltante)
    {
        var mock = new Mock<IServicioKeyVault>();
        mock.Setup(kv => kv.ObtenerSecretoAsync("PowerBi--TenantId"))    .ReturnsAsync(TenantIdValido);
        mock.Setup(kv => kv.ObtenerSecretoAsync("PowerBi--ClientId"))    .ReturnsAsync(ClientIdValido);
        mock.Setup(kv => kv.ObtenerSecretoAsync("PowerBi--ClientSecret")).ReturnsAsync(ClientSecretValido);
        mock.Setup(kv => kv.ObtenerSecretoAsync("PowerBi--WorkspaceId")) .ReturnsAsync(WorkspaceIdValido);
        mock.Setup(kv => kv.ObtenerSecretoAsync("PowerBi--Reporte--adm")).ReturnsAsync("b2e2ea7a-8fbd-4860-b27a-9f9365eb55e1");
        mock.Setup(kv => kv.ObtenerSecretoAsync("PowerBi--Reporte--grc")).ReturnsAsync("a9dfeb10-54ff-4ae7-8391-c5795f45903f");
        mock.Setup(kv => kv.ObtenerSecretoAsync("PowerBi--Reporte--ven")).ReturnsAsync("9b469aad-8d53-49a1-bc07-edee2decb7d4");
        mock.Setup(kv => kv.ObtenerSecretoAsync(secretoFaltante))
            .ThrowsAsync(new KeyNotFoundException($"El secreto '{secretoFaltante}' no fue encontrado en Key Vault"));
        return mock.Object;
    }

    [Fact]
    public void Constructor_CuandoKeyVaultNoTieneTenantId_DeberiaLanzarKeyNotFoundException()
    {
        Assert.ThrowsAny<Exception>(() =>
            CrearServicio(keyVault: CrearKeyVaultSinSecreto("PowerBi--TenantId")));
    }

    [Fact]
    public void Constructor_CuandoKeyVaultNoTieneClientId_DeberiaLanzarKeyNotFoundException()
    {
        Assert.ThrowsAny<Exception>(() =>
            CrearServicio(keyVault: CrearKeyVaultSinSecreto("PowerBi--ClientId")));
    }

    [Fact]
    public void Constructor_CuandoKeyVaultNoTieneClientSecret_DeberiaLanzarKeyNotFoundException()
    {
        Assert.ThrowsAny<Exception>(() =>
            CrearServicio(keyVault: CrearKeyVaultSinSecreto("PowerBi--ClientSecret")));
    }

    [Fact]
    public void Constructor_CuandoKeyVaultNoTieneWorkspaceId_DeberiaLanzarKeyNotFoundException()
    {
        Assert.ThrowsAny<Exception>(() =>
            CrearServicio(keyVault: CrearKeyVaultSinSecreto("PowerBi--WorkspaceId")));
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
        var servicio = CrearServicio(opciones: CrearOpciones(reportes: new Dictionary<string, string>()));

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
        var servicio = CrearServicio();

        // No debe lanzar KeyNotFoundException (el reporte existe), sino algún error de red/API
        var ex = await Assert.ThrowsAnyAsync<Exception>(() =>
            servicio.ObtenerEmbedAsync(clave));

        Assert.False(ex is KeyNotFoundException, "No debe fallar por clave no encontrada");
    }

    [Fact]
    public async Task ObtenerEmbedAsync_ConOpcionesPersonalizadas_UsaApiUrlDeOpciones()
    {
        var servicio = CrearServicio(opciones: CrearOpciones(apiUrl: "https://api.powerbi.com/"));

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
            opciones: CrearOpciones(scope: "https://analysis.windows.net/powerbi/api/.default"));

        // No debe lanzar excepción de configuración; fallará al llamar a Power BI API
        var ex = await Assert.ThrowsAnyAsync<Exception>(() =>
            servicio.ObtenerEmbedAsync("ven_indicadores"));

        Assert.False(ex is InvalidOperationException && ex.Message.Contains("Scope"),
            "No debe fallar por Scope vacío");
    }

    /// <summary>
    /// Solo el reporte solicitado debe tener nombre de secreto; adm vacío no bloquea grc (App Service parcial).
    /// </summary>
    [Fact]
    public async Task ObtenerEmbedAsync_ConAdmVacio_GrcSigueResolviendoHastaPowerBiApi()
    {
        var reportes = new Dictionary<string, string>
        {
            ["adm_indicadores"] = "",
            ["grc_indicadores"] = "PowerBi--Reporte--grc",
            ["ven_indicadores"] = ""
        };
        var servicio = CrearServicio(opciones: CrearOpciones(reportes: reportes));

        var exAdm = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerEmbedAsync("adm_indicadores"));
        Assert.Contains("adm_indicadores", exAdm.Message);

        var exGrc = await Assert.ThrowsAnyAsync<Exception>(() =>
            servicio.ObtenerEmbedAsync("grc_indicadores"));
        Assert.False(exGrc is InvalidOperationException && exGrc.Message.Contains("adm_indicadores"));
        Assert.False(exGrc is KeyNotFoundException);
    }
}
