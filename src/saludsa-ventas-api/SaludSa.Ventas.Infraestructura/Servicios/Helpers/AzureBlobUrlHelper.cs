using Microsoft.Extensions.Configuration;

namespace SaludSa.Ventas.Infraestructura.Servicios.Helpers;

/// <summary>
/// Extrae contenedor y nombre de blob desde una URL de Azure Blob Storage.
/// Compartido por <c>ExportarVentasExcelServicio</c> (logo Excel) y exportación PDF ficha cliente.
/// </summary>
internal static class AzureBlobUrlHelper
{
    /// <summary>
    /// Clave de configuración; variable de entorno equivalente: <c>Exportacion__AzureBlobHostSuffix</c>.
    /// </summary>
    internal const string ClaveAzureBlobHostSuffix = "Exportacion:AzureBlobHostSuffix";

    private const string SufijoHostBlobAzurePublicoPorDefecto = ".blob.core.windows.net";

    /// <summary>
    /// Obtiene el sufijo de host esperado en la URL del blob (p. ej. cloud público o Government).
    /// </summary>
    /// <param name="configuration">Configuración de la aplicación; si la clave no existe, se usa el sufijo del cloud público Azure.</param>
    /// <returns>Fragmento que debe aparecer en <c>Uri.Host</c> (sin comodines).</returns>
    public static string ObtenerSufijoHostBlobAzure(IConfiguration? configuration)
    {
        var valor = configuration?[ClaveAzureBlobHostSuffix];
        return string.IsNullOrWhiteSpace(valor) ? SufijoHostBlobAzurePublicoPorDefecto : valor.Trim();
    }

    /// <summary>
    /// Parsea una URL con host que contiene <paramref name="blobHostSuffix"/> (contenedor en el primer segmento de ruta).
    /// </summary>
    /// <param name="url">URL absoluta del blob.</param>
    /// <param name="blobHostSuffix">Sufijo o fragmento del host (p. ej. desde <see cref="ObtenerSufijoHostBlobAzure"/>).</param>
    /// <returns>Contenedor y ruta del blob, o <c>(null, null)</c> si no aplica.</returns>
    public static (string? Contenedor, string? NombreBlob) ExtraerContenedorYNombreBlob(string url, string blobHostSuffix)
    {
        if (string.IsNullOrWhiteSpace(blobHostSuffix) ||
            string.IsNullOrWhiteSpace(url) ||
            !Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            !uri.Host.Contains(blobHostSuffix, StringComparison.OrdinalIgnoreCase))
        {
            return (null, null);
        }

        var segments = uri.Segments;
        if (segments.Length < 3)
        {
            return (null, null);
        }

        var containerName = segments[1].TrimEnd('/');
        var blobName = string.Join("", segments.Skip(2)).TrimStart('/');
        blobName = Uri.UnescapeDataString(blobName);
        return (containerName, blobName);
    }
}
