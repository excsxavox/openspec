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
/// Los GUID de cada reporte se resuelven de Key Vault solo para el <paramref name="reporteKey"/> solicitado,
/// para no exigir configurar los tres reportes en App Service cuando solo se usa uno.
/// </summary>
public class PowerBiEmbedServicio : IPowerBiEmbedServicio
{
    private readonly ILoggerPort _logger;
    private readonly IServicioKeyVault _keyVault;
    private readonly PowerBiOpciones _opciones;
    private readonly Uri _powerBiApiUrl;
    private readonly string[] _powerBiScopes;
    private readonly string _tenantId;
    private readonly string _clientId;
    private readonly string _clientSecret;
    private readonly string _workspaceId;

    /// <summary>
    /// Inicializa el servicio resolviendo credenciales comunes desde Key Vault.
    /// </summary>
    public PowerBiEmbedServicio(ILoggerPort logger, PowerBiOpciones opciones, IServicioKeyVault keyVault)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(opciones);
        ArgumentNullException.ThrowIfNull(keyVault);

        _logger   = logger;
        _keyVault = keyVault;
        _opciones = opciones;

        if (string.IsNullOrWhiteSpace(opciones.ApiUrl))
            throw new InvalidOperationException("PowerBi:ApiUrl no está configurado.");
        if (string.IsNullOrWhiteSpace(opciones.Scope))
            throw new InvalidOperationException("PowerBi:Scope no está configurado.");

        _tenantId     = ObtenerSecreto(keyVault, "PowerBi--TenantId",     "PowerBi:TenantId");
        _clientId     = ObtenerSecreto(keyVault, "PowerBi--ClientId",     "PowerBi:ClientId");
        _clientSecret = ObtenerSecreto(keyVault, "PowerBi--ClientSecret", "PowerBi:ClientSecret");
        _workspaceId  = ObtenerSecreto(keyVault, "PowerBi--WorkspaceId",  "PowerBi:WorkspaceId");

        _powerBiApiUrl = new Uri(opciones.ApiUrl);
        _powerBiScopes = [opciones.Scope];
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
        if (!_opciones.Reportes.TryGetValue(reporteKey, out var nombreSecreto))
            throw new KeyNotFoundException(
                $"Reporte '{reporteKey}' no encontrado en configuración. " +
                $"Claves válidas: adm_indicadores, grc_indicadores, ven_indicadores.");

        if (string.IsNullOrWhiteSpace(nombreSecreto))
        {
            throw new InvalidOperationException(
                $"PowerBi:Reportes:{reporteKey} no tiene nombre de secreto. En Azure App Service defina " +
                $"PowerBi__Reportes__{reporteKey} con el nombre del secreto en Key Vault (ej. PowerBi--Reporte--grc).");
        }

        var reporteIdStr = ObtenerSecreto(_keyVault, nombreSecreto.Trim(), $"PowerBi:Reportes:{reporteKey}");
        var workspaceId  = Guid.Parse(_workspaceId);
        var reportId       = Guid.Parse(reporteIdStr);

        _logger.Info("Generando embed token",
            new Dictionary<string, string>
            {
                { "ReporteKey", reporteKey },
                { "ReportId", reportId.ToString() },
                { "WorkspaceId", workspaceId.ToString() }
            });

        var accessToken = await ObtenerAccessTokenAsync();

        var tokenCredentials = new TokenCredentials(accessToken, "Bearer");
        using var client = new PowerBIClient(_powerBiApiUrl, tokenCredentials);

        var report = await client.Reports.GetReportInGroupAsync(workspaceId, reportId, cancellationToken);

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

    private async Task<string> ObtenerAccessTokenAsync()
    {
        var app = ConfidentialClientApplicationBuilder
            .Create(_clientId)
            .WithClientSecret(_clientSecret)
            .WithAuthority($"https://login.microsoftonline.com/{_tenantId}")
            .Build();

        var result = await app
            .AcquireTokenForClient(_powerBiScopes)
            .ExecuteAsync();

        return result.AccessToken;
    }
}
