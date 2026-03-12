using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Client;
using Microsoft.PowerBI.Api;
using Microsoft.PowerBI.Api.Models;
using Microsoft.Rest;
using Reportes.Aplicacion.Configuracion;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de embed de Power BI usando Service Principal (App Owns Data).
/// Usa las credenciales de la sección "PowerBi" (Service Principal dedicado para Power BI).
/// </summary>
public class PowerBiEmbedServicio : IPowerBiEmbedServicio
{
    private readonly IConfiguration _configuration;
    private readonly ILoggerPort _logger;
    private readonly Uri _powerBiApiUrl;
    private readonly string[] _powerBiScopes;

    /// <summary>
    /// Inicializa el servicio con la configuración de la aplicación.
    /// </summary>
    public PowerBiEmbedServicio(IConfiguration configuration, ILoggerPort logger, IOptions<PowerBiOpciones> opciones)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        var powerBiOpciones = opciones?.Value ?? throw new ArgumentNullException(nameof(opciones));

        if (string.IsNullOrWhiteSpace(powerBiOpciones.ApiUrl))
            throw new InvalidOperationException("PowerBi:ApiUrl no está configurado en appsettings.json.");
        if (string.IsNullOrWhiteSpace(powerBiOpciones.Scope))
            throw new InvalidOperationException("PowerBi:Scope no está configurado en appsettings.json.");

        _powerBiApiUrl = new Uri(powerBiOpciones.ApiUrl);
        _powerBiScopes = [powerBiOpciones.Scope];
    }

    /// <inheritdoc />
    public async Task<PowerBiEmbedDto> ObtenerEmbedAsync(string reporteKey, CancellationToken cancellationToken = default)
    {
        // ─── 1. Leer configuración ────────────────────────────────────────────
        var reporteIdStr = _configuration[$"PowerBi:Reportes:{reporteKey}"]
            ?? throw new KeyNotFoundException(
                $"Reporte '{reporteKey}' no encontrado en configuración. " +
                $"Claves válidas: adm_indicadores, grc_indicadores, ven_indicadores.");

        var workspaceIdStr = _configuration["PowerBi:WorkspaceId"]
            ?? throw new InvalidOperationException("PowerBi:WorkspaceId no está configurado.");

        var workspaceId = Guid.Parse(workspaceIdStr);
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
        var tenantId     = _configuration["PowerBi:TenantId"]
            ?? throw new InvalidOperationException("PowerBi:TenantId no configurado.");
        var clientId     = _configuration["PowerBi:ClientId"]
            ?? throw new InvalidOperationException("PowerBi:ClientId no configurado.");
        var clientSecret = _configuration["PowerBi:ClientSecret"]
            ?? throw new InvalidOperationException("PowerBi:ClientSecret no configurado.");

        var app = ConfidentialClientApplicationBuilder
            .Create(clientId)
            .WithClientSecret(clientSecret)
            .WithAuthority($"https://login.microsoftonline.com/{tenantId}")
            .Build();

        var result = await app
            .AcquireTokenForClient(_powerBiScopes)
            .ExecuteAsync();

        return result.AccessToken;
    }
}
