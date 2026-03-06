using System.Net.Http;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Menu.Api.Grpc;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Lee el contenido de configuración resolviendo la URL desde la base de datos (ParametrizacionVentana vía Menu API)
/// y descargando el JSON desde esa URL. Se usa cuando ConfiguracionNuevaVenta:Origen = "Blob".
/// Si la URL es de Azure Blob Storage (blob.core.windows.net), descarga con la connection string de Key Vault para evitar error 409 (acceso público no permitido).
/// </summary>
public class LectorContenidoConfiguracionDesdeBase : ILectorContenidoConfiguracion
{
    private const string PrefijoRutaNuevaVenta = "NuevaVenta/";
    private const string HostBlobAzure = "blob.core.windows.net";
    private readonly MenuGrpc.MenuGrpcClient _menuClient;
    private readonly ConfiguracionNuevaVentaBlobOpciones _opciones;
    private readonly IObtenerIdCompaniaUsuarioPort _obtenerIdCompaniaUsuario;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IServicioKeyVault _servicioKeyVault;

    /// <summary>
    /// Inicializa el lector con el cliente gRPC de Menu, opciones, puerto de compañía, HttpClient y Key Vault.
    /// </summary>
    public LectorContenidoConfiguracionDesdeBase(
        MenuGrpc.MenuGrpcClient menuClient,
        IOptions<ConfiguracionNuevaVentaBlobOpciones> opciones,
        IObtenerIdCompaniaUsuarioPort obtenerIdCompaniaUsuario,
        IHttpClientFactory httpClientFactory,
        IServicioKeyVault servicioKeyVault)
    {
        _menuClient = menuClient ?? throw new ArgumentNullException(nameof(menuClient));
        _opciones = opciones?.Value ?? throw new ArgumentNullException(nameof(opciones));
        _obtenerIdCompaniaUsuario = obtenerIdCompaniaUsuario ?? throw new ArgumentNullException(nameof(obtenerIdCompaniaUsuario));
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _servicioKeyVault = servicioKeyVault ?? throw new ArgumentNullException(nameof(servicioKeyVault));
    }

    /// <inheritdoc />
    public async Task<string> ObtenerContenidoAsync(string rutaRelativa, string? codigoParametrizacion = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rutaRelativa))
            throw new ArgumentException("La ruta relativa no puede ser nula o vacía.", nameof(rutaRelativa));

        var codigoConfiguracion = !string.IsNullOrWhiteSpace(codigoParametrizacion)
            ? codigoParametrizacion.Trim()
            : ExtraerCodigoConfiguracion(rutaRelativa);
        var idCompania = await ObtenerIdCompaniaAsync(cancellationToken).ConfigureAwait(false);
        var idComponenteUI = await ObtenerIdComponenteNuevaVentaAsync(cancellationToken).ConfigureAwait(false);

        var request = new ObtenerParametrizacionVentanaSolicitud
        {
            IdComponente = idComponenteUI.ToString(),
            IdCompania = idCompania.ToString(),
            CodigoConfiguracion = codigoConfiguracion
        };

        var response = await _menuClient.ObtenerParametrizacionVentanaAsync(request, cancellationToken: cancellationToken).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(response.UrlJson))
        {
            throw new FileNotFoundException(
                $"No se encontró parametrización activa para componente={idComponenteUI}, compañía={idCompania}, código={codigoConfiguracion}. " +
                "Verifique que exista un registro en ParametrizacionVentana con esa combinación.");
        }

        var urlJson = response.UrlJson.Trim();
        return await DescargarContenidoDesdeUrlAsync(urlJson, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Descarga el contenido desde una URL: Azure Blob (con auth Key Vault) o HTTP.
    /// </summary>
    private async Task<string> DescargarContenidoDesdeUrlAsync(string url, CancellationToken cancellationToken)
    {
        if (url.Contains(HostBlobAzure, StringComparison.OrdinalIgnoreCase))
        {
            var contenido = await DescargarDesdeBlobConAuthAsync(url, cancellationToken).ConfigureAwait(false);
            if (contenido != null)
                return contenido;

            throw new InvalidOperationException(
                "La URL de parametrización apunta a Azure Blob Storage pero la descarga con autenticación falló. " +
                "Verifique que Key Vault tenga el secreto " + _opciones.NombreSecretoConnectionString +
                " y que la connection string corresponda a la misma cuenta de almacenamiento.");
        }

        return await DescargarConHttpClientAsync(url, cancellationToken).ConfigureAwait(false);
    }

    private async Task<string> DescargarConHttpClientAsync(string url, CancellationToken cancellationToken)
    {
        var httpClient = _httpClientFactory.CreateClient();
        return await httpClient.GetStringAsync(new Uri(url), cancellationToken).ConfigureAwait(false) ?? string.Empty;
    }

    /// <summary>
    /// Descarga el contenido desde una URL de Azure Blob usando la connection string de Key Vault (evita 409 por acceso público deshabilitado).
    /// </summary>
    /// <returns>El contenido del blob como string, o null si la URL no es válida o falla la descarga.</returns>
    private async Task<string?> DescargarDesdeBlobConAuthAsync(string urlBlob, CancellationToken cancellationToken)
    {
        if (!IntentarParsearUrlBlob(urlBlob, out var containerName, out var blobName))
            return null;

        var connectionString = await _servicioKeyVault.ObtenerSecretoAsync(_opciones.NombreSecretoConnectionString).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(connectionString))
            return null;

        var blobServiceClient = new BlobServiceClient(connectionString);
        var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
        var blobClient = containerClient.GetBlobClient(blobName);
        var response = await blobClient.DownloadContentAsync(cancellationToken).ConfigureAwait(false);
        return response.Value.Content.ToString();
    }

    /// <summary>
    /// Parsea una URL de Azure Blob y extrae nombre de contenedor y blob. Devuelve false si la URL no es válida.
    /// </summary>
    private static bool IntentarParsearUrlBlob(string urlBlob, out string containerName, out string blobName)
    {
        containerName = string.Empty;
        blobName = string.Empty;

        if (!Uri.TryCreate(urlBlob, UriKind.Absolute, out var uri) || uri.Segments.Length < 2)
            return false;

        containerName = uri.Segments[1].TrimEnd('/');
        blobName = Uri.UnescapeDataString(string.Join("", uri.Segments.Skip(2)).TrimStart('/'));
        return !string.IsNullOrEmpty(containerName) && !string.IsNullOrEmpty(blobName);
    }

    /// <summary>
    /// Extrae el código de configuración desde la ruta relativa (ej: NuevaVenta/consultar-cliente-config.json -> consultar-cliente-config).
    /// </summary>
    private static string ExtraerCodigoConfiguracion(string rutaRelativa)
    {
        var normalizada = rutaRelativa.Replace('\\', '/').TrimStart('/');
        if (normalizada.StartsWith(PrefijoRutaNuevaVenta, StringComparison.OrdinalIgnoreCase))
        {
            normalizada = normalizada.Substring(PrefijoRutaNuevaVenta.Length);
        }

        var nombreArchivo = normalizada.Contains('/')
            ? normalizada.Substring(normalizada.LastIndexOf('/') + 1)
            : normalizada;
        var sinExtension = nombreArchivo.Contains('.')
            ? nombreArchivo.Substring(0, nombreArchivo.LastIndexOf('.'))
            : nombreArchivo;
        return sinExtension;
    }

    /// <summary>
    /// Obtiene IdCompania del usuario logeado (token). Si no hay compañía, devuelve Guid.Empty para consultar configuraciones globales (IdCompania vacío en base).
    /// </summary>
    private async Task<Guid> ObtenerIdCompaniaAsync(CancellationToken cancellationToken)
    {
        var id = await _obtenerIdCompaniaUsuario.ObtenerAsync(cancellationToken).ConfigureAwait(false);
        if (id.HasValue && id.Value != Guid.Empty)
        {
            return id.Value;
        }

        // Sin compañía en token: se usa Guid.Empty para que Menu devuelva parametrizaciones globales (IdCompania = Guid.Empty = "para todos").
        return Guid.Empty;
    }

    private async Task<Guid> ObtenerIdComponenteNuevaVentaAsync(CancellationToken cancellationToken)
    {
        var codigo = _opciones.CodigoComponenteNuevaVenta ?? "nueva-venta";
        var request = new ObtenerComponentePorCodigoSolicitud { Codigo = codigo };
        var response = await _menuClient.ObtenerComponentePorCodigoAsync(
            request,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        if (response?.Componente == null || string.IsNullOrEmpty(response.Componente.Id))
        {
            throw new InvalidOperationException(
                $"No se encontró el componente UI con código '{codigo}' en Menu. " +
                "Verifique que exista en ComponentesUI y ConfiguracionNuevaVenta:CodigoComponenteNuevaVenta.");
        }

        return Guid.Parse(response.Componente.Id);
    }
}
