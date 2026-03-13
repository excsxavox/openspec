using Microsoft.Identity.Client;
using Microsoft.PowerBI.Api;
using Microsoft.PowerBI.Api.Models;
using Microsoft.Rest;
using Reportes.Aplicacion.Configuracion;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de embed de Power BI usando Service Principal (App Owns Data).
/// Las credenciales sensibles (TenantId, ClientId, ClientSecret, WorkspaceId) se obtienen
/// desde Key Vault usando <see cref="IServicioKeyVault"/>.
/// </summary>
public class PowerBiEmbedServicio : IPowerBiEmbedServicio
{
    private readonly ILoggerPort _logger;
    private readonly PowerBiOpciones _opciones;
    private readonly Uri _powerBiApiUrl;
    private readonly string[] _powerBiScopes;

    /// <summary>
    /// Inicializa el servicio resolviendo credenciales sensibles desde Key Vault.
    /// </summary>
    public PowerBiEmbedServicio(ILoggerPort logger, PowerBiOpciones opciones, IServicioKeyVault keyVault)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(opciones);
        ArgumentNullException.ThrowIfNull(keyVault);

        _logger   = logger;
        _opciones = opciones;

        if (string.IsNullOrWhiteSpace(_opciones.ApiUrl))
            throw new InvalidOperationException("PowerBi:ApiUrl no está configurado.");
        if (string.IsNullOrWhiteSpace(_opciones.Scope))
            throw new InvalidOperationException("PowerBi:Scope no está configurado.");

        _opciones.TenantId     = ObtenerSecreto(keyVault, "PowerBi--TenantId",     "PowerBi:TenantId");
        _opciones.ClientId     = ObtenerSecreto(keyVault, "PowerBi--ClientId",     "PowerBi:ClientId");
        _opciones.ClientSecret = ObtenerSecreto(keyVault, "PowerBi--ClientSecret", "PowerBi:ClientSecret");
        _opciones.WorkspaceId  = ObtenerSecreto(keyVault, "PowerBi--WorkspaceId",  "PowerBi:WorkspaceId");

        foreach (var (clave, nombreSecreto) in _opciones.Reportes)
            _opciones.Reportes[clave] = ObtenerSecreto(keyVault, nombreSecreto, $"PowerBi:Reportes:{clave}");

        _powerBiApiUrl = new Uri(_opciones.ApiUrl);
        _powerBiScopes = [_opciones.Scope];
    }

    private static string ObtenerSecreto(IServicioKeyVault keyVault, string nombreSecreto, string nombreConfiguracion)
    {
        var valor = keyVault.ObtenerSecretoAsync(nombreSecreto).GetAwaiter().GetResult();

        if (string.IsNullOrWhiteSpace(valor))
            throw new InvalidOperationException($"{nombreConfiguracion} no está configurado en Key Vault.");

        return valor;
    }

    /// <inheritdoc />
    public async Task<PowerBiEmbedDto> ObtenerEmbedAsync(string reporteKey, CancellationToken cancellationToken = default)
    {
        // ─── 1. Leer configuración ────────────────────────────────────────────
        if (_opciones.Reportes == null || !_opciones.Reportes.TryGetValue(reporteKey, out var reporteIdStr) || string.IsNullOrWhiteSpace(reporteIdStr))
            throw new KeyNotFoundException(
                $"Reporte '{reporteKey}' no encontrado en configuración. " +
                $"Claves válidas: adm_indicadores, grc_indicadores, ven_indicadores.");

        var workspaceId = Guid.Parse(_opciones.WorkspaceId);
        var reportId    = Guid.Parse(reporteIdStr);

        _logger.Info("Generando embed token",
            new Dictionary<string, string>
            {
                { "ReporteKey", reporteKey },
                { "ReportId", reportId.ToString() },
                { "WorkspaceId", workspaceId.ToString() }
            });

        // ─── 2. Autenticación con Entra ID (Service Principal de Fabric) ──────
        var accessToken = await ObtenerAccessTokenAsync();

        // ─── 3. Llamar a la Power BI REST API ────────────────────────────────
        var tokenCredentials = new TokenCredentials(accessToken, "Bearer");
        using var client = new PowerBIClient(_powerBiApiUrl, tokenCredentials);

        // Obtener datos del reporte (incluye EmbedUrl y DatasetId)
        var report = await client.Reports.GetReportInGroupAsync(workspaceId, reportId, cancellationToken);

        // Generar embed token v2: incluye reporte + dataset.
        var tokenRequestV2 = new GenerateTokenRequestV2(
            datasets: new List<GenerateTokenRequestV2Dataset> { new GenerateTokenRequestV2Dataset(report.DatasetId) },
            reports:  new List<GenerateTokenRequestV2Report>  { new GenerateTokenRequestV2Report(reportId, allowEdit: false) }
        );
        var embedToken = await client.EmbedToken.GenerateTokenAsync(tokenRequestV2, cancellationToken);

        _logger.Info("Embed token generado",
            new Dictionary<string, string>
            {
                { "ReporteKey", reporteKey },
                { "Expiration", embedToken.Expiration == default ? string.Empty : embedToken.Expiration.ToString("O") }
            });

        return new PowerBiEmbedDto
        {
            EmbedUrl   = report.EmbedUrl,
            EmbedToken = embedToken.Token,
            ReportId   = reportId.ToString(),
            Expiration = embedToken.Expiration == default ? DateTime.UtcNow.AddHours(1) : embedToken.Expiration
        };
    }

    // ─── Auth helper ─────────────────────────────────────────────────────────

    private async Task<string> ObtenerAccessTokenAsync()
    {
        var app = ConfidentialClientApplicationBuilder
            .Create(_opciones.ClientId)
            .WithClientSecret(_opciones.ClientSecret)
            .WithAuthority($"https://login.microsoftonline.com/{_opciones.TenantId}")
            .Build();

        var result = await app
            .AcquireTokenForClient(_powerBiScopes)
            .ExecuteAsync();

        return result.AccessToken;
    }
}
