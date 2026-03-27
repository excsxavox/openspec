using Grpc.Core;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que obtiene el nombre de compañía mediante gRPC
/// </summary>
public class ServicioCompania : IServicioCompania
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogIdTenant = "IdTenant";
    private const string BlobHostSuffix = "blob.core.windows.net";

    private readonly IUsuariosGrpcClient _usuariosGrpcClient;
    private readonly IBlobStorageGrpcClient _blobStorageGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del servicio
    /// </summary>
    public ServicioCompania(
        IUsuariosGrpcClient usuariosGrpcClient,
        IBlobStorageGrpcClient blobStorageGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _usuariosGrpcClient = usuariosGrpcClient ?? throw new ArgumentNullException(nameof(usuariosGrpcClient));
        _blobStorageGrpcClient = blobStorageGrpcClient ?? throw new ArgumentNullException(nameof(blobStorageGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<Resultado<string?>> ObtenerNombreCompaniaAsync(
        Guid idTenant,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var (idAffinity, encontrado, nombreCompania, _, _, _) = await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(
                idTenant, cancellationToken);

            if (!string.IsNullOrWhiteSpace(nombreCompania))
            {
                return Resultado<string?>.Exito(nombreCompania);
            }

            // Fallback: si tenemos IdAffinity pero nombre vacío (ej. RazonSocial null en BD), intentar por IdAffinity
            if (encontrado && idAffinity.HasValue)
            {
                var (encontradoPorAffinity, nombrePorAffinity, _, _) = await _usuariosGrpcClient.ObtenerLogoUrlPorIdAffinityAsync(
                    idAffinity.Value, cancellationToken);
                if (encontradoPorAffinity && !string.IsNullOrWhiteSpace(nombrePorAffinity))
                {
                    return Resultado<string?>.Exito(nombrePorAffinity);
                }
            }

            if (!encontrado)
            {
                _loggerEventGrid.Warning(
                    "Compania no encontrada por IdTenant (registrar en Usuarios: CompaniaNegocio con IdTenant y Compania.RazonSocial)",
                    new Dictionary<string, string> { { ClaveLogIdTenant, idTenant.ToString() } });
            }
            else
            {
                _loggerEventGrid.Warning(
                    "Compania encontrada pero NombreCompania vacío (completar Compania.RazonSocial en Usuarios)",
                    new Dictionary<string, string> { { ClaveLogIdTenant, idTenant.ToString() } });
            }

            return Resultado<string?>.Exito(null);
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            _loggerEventGrid.Warning(
                "Compania no encontrada por IdTenant mediante gRPC",
                new Dictionary<string, string>
                {
                    { ClaveLogIdTenant, idTenant.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return Resultado<string?>.Exito(null);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener nombre de compañía mediante gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdTenant, idTenant.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return Resultado<string?>.Fallo(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<Resultado<ContextoSponsorDto>> ObtenerContextoSponsorAsync(
        int? idAffinity,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        if (idAffinity.HasValue && idAffinity.Value > 0)
        {
            try
            {
                var (_, nombreCompania, logoUrl, _) = await _usuariosGrpcClient.ObtenerLogoUrlPorIdAffinityAsync(
                    idAffinity.Value, cancellationToken);
                var logoBase64 = await ObtenerLogoComoBase64Async(logoUrl, cancellationToken);
                var dto = new ContextoSponsorDto
                {
                    LogoUrl = logoBase64 ?? string.Empty,
                    NombreSponsor = nombreCompania ?? string.Empty
                };
                return Resultado<ContextoSponsorDto>.Exito(dto);
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
            {
                _loggerEventGrid.Warning(
                    "Contexto sponsor no encontrado por IdAffinity",
                    new Dictionary<string, string> { { "IdAffinity", idAffinity.Value.ToString() }, { ClaveLogMensaje, ex.Message } });
                return Resultado<ContextoSponsorDto>.Exito(new ContextoSponsorDto { LogoUrl = string.Empty, NombreSponsor = string.Empty });
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error("Error al obtener contexto sponsor por IdAffinity", ex,
                    new Dictionary<string, string> { { "IdAffinity", idAffinity.Value.ToString() }, { ClaveLogMensaje, ex.Message } });
                return Resultado<ContextoSponsorDto>.Fallo(ex.Message);
            }
        }

        if (idCompania.HasValue && idCompania.Value != Guid.Empty)
        {
            try
            {
                var (_, _, nombreCompania, logoUrl, _, _) = await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(
                    idCompania.Value, cancellationToken);
                var logoBase64 = await ObtenerLogoComoBase64Async(logoUrl, cancellationToken);
                var dto = new ContextoSponsorDto
                {
                    LogoUrl = logoBase64 ?? string.Empty,
                    NombreSponsor = nombreCompania ?? string.Empty
                };
                return Resultado<ContextoSponsorDto>.Exito(dto);
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
            {
                _loggerEventGrid.Warning(
                    "Contexto sponsor no encontrado por IdCompania",
                    new Dictionary<string, string> { { ClaveLogIdTenant, idCompania.Value.ToString() }, { ClaveLogMensaje, ex.Message } });
                return Resultado<ContextoSponsorDto>.Exito(new ContextoSponsorDto { LogoUrl = string.Empty, NombreSponsor = string.Empty });
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error("Error al obtener contexto sponsor por IdCompania", ex,
                    new Dictionary<string, string> { { ClaveLogIdTenant, idCompania.Value.ToString() }, { ClaveLogMensaje, ex.Message } });
                return Resultado<ContextoSponsorDto>.Fallo(ex.Message);
            }
        }

        return Resultado<ContextoSponsorDto>.Fallo("Se requiere idAffinity o idCompania.");
    }

    /// <summary>
    /// Obtiene el logo en formato data URI (base64) usando gRPC de Digitalización (Blob).
    /// Si la URL no es de blob.core.windows.net, retorna null.
    /// </summary>
    private async Task<string?> ObtenerLogoComoBase64Async(string? urlLogo, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(urlLogo))
            return null;

        if (!urlLogo.Contains(BlobHostSuffix, StringComparison.OrdinalIgnoreCase))
            return null;

        if (!IntentarParsearUrlBlob(urlLogo, out var contenedor, out var nombreBlob))
            return null;

        try
        {
            var bytes = await _blobStorageGrpcClient.ObtenerBlobAsync(
                contenedor,
                nombreBlob,
                nombreConexion: null,
                cancellationToken);

            if (bytes == null || bytes.Length == 0)
                return null;

            var mimeType = ObtenerMimeTypePorExtension(nombreBlob);
            var base64 = Convert.ToBase64String(bytes);
            return $"data:{mimeType};base64,{base64}";
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "No se pudo obtener logo como base64 desde gRPC Blob (Digitalización)",
                new Dictionary<string, string>
                {
                    { "LogoUrl", urlLogo },
                    { ClaveLogMensaje, ex.Message }
                });
            return null;
        }
    }

    private static bool IntentarParsearUrlBlob(string url, out string contenedor, out string nombreBlob)
    {
        contenedor = string.Empty;
        nombreBlob = string.Empty;

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Segments.Length < 3)
            return false;

        // Formato: https://cuenta.blob.core.windows.net/contenedor/ruta/al/archivo.png
        contenedor = Uri.UnescapeDataString(uri.Segments[1].Trim('/'));
        nombreBlob = Uri.UnescapeDataString(string.Join("", uri.Segments.Skip(2)).TrimStart('/'));

        return !string.IsNullOrEmpty(contenedor) && !string.IsNullOrEmpty(nombreBlob);
    }

    private static string ObtenerMimeTypePorExtension(string nombreBlob)
    {
        var ext = Path.GetExtension(nombreBlob).ToLowerInvariant();
        return ext switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".svg" => "image/svg+xml",
            _ => "image/png"
        };
    }
}
