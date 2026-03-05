using Azure.Storage.Blobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Core.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Opciones para cargar configuraciones de Nueva Venta (Local o Azure Blob Storage).
/// </summary>
public class ConfiguracionNuevaVentaBlobOpciones
{
    /// <summary>
    /// Sección de configuración por defecto.
    /// </summary>
    public const string SectionName = "ConfiguracionNuevaVenta";

    /// <summary>
    /// Origen de la configuración: "Local" (disco) o "Blob" (Azure Blob Storage).
    /// Por defecto: Local.
    /// </summary>
    public string Origen { get; set; } = "Local";

    /// <summary>
    /// Nombre del contenedor de blobs donde están los JSON (ej: configuraciones-venta). Solo aplica si Origen = Blob.
    /// </summary>
    public string NombreContenedor { get; set; } = "configuraciones-venta";

    /// <summary>
    /// Nombre del secreto en Key Vault que contiene la connection string del storage. Solo aplica si Origen = Blob (contenedor fijo).
    /// Si no se especifica, se usa <see cref="NombreSecretoConnectionStringDefault"/>.
    /// </summary>
    public string NombreSecretoConnectionString { get; set; } = NombreSecretoConnectionStringDefault;

    /// <summary>
    /// Valor por defecto del nombre del secreto de la connection string.
    /// </summary>
    public const string NombreSecretoConnectionStringDefault = "AzureStorage--ConnectionString";

    /// <summary>
    /// Código del componente UI de nueva venta en Menu (ej: nueva-venta). Usado cuando Origen = Blob para resolver IdComponenteUI vía gRPC Menu.
    /// </summary>
    public string CodigoComponenteNuevaVenta { get; set; } = "nueva-venta";

    /// <summary>
    /// Id de compañía por defecto cuando el usuario no está autenticado (desarrollo). Opcional.
    /// </summary>
    public string? IdCompaniaPorDefecto { get; set; }
}

/// <summary>
/// Lee archivos de configuración desde un contenedor de Azure Blob Storage.
/// La ruta relativa se usa como nombre del blob (ej: NuevaVenta/consultar-cliente-config.json).
/// </summary>
public class LectorContenidoConfiguracionBlob : ILectorContenidoConfiguracion
{
    private readonly IServicioKeyVault _servicioKeyVault;
    private readonly ConfiguracionNuevaVentaBlobOpciones _opciones;
    private BlobContainerClient? _containerClient;
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    /// <summary>
    /// Inicializa el lector con opciones y dependencias para acceder a Key Vault.
    /// </summary>
    public LectorContenidoConfiguracionBlob(
        IServicioKeyVault servicioKeyVault,
        IOptions<ConfiguracionNuevaVentaBlobOpciones> opciones)
    {
        _servicioKeyVault = servicioKeyVault ?? throw new ArgumentNullException(nameof(servicioKeyVault));
        _opciones = opciones?.Value ?? throw new ArgumentNullException(nameof(opciones));
    }

    /// <inheritdoc />
    public async Task<string> ObtenerContenidoAsync(string rutaRelativa, CancellationToken cancellationToken = default, string? codigoParametrizacion = null)
    {
        if (string.IsNullOrWhiteSpace(rutaRelativa))
        {
            throw new ArgumentException("La ruta relativa no puede ser nula o vacía.", nameof(rutaRelativa));
        }

        var container = await ObtenerContainerClientAsync(cancellationToken).ConfigureAwait(false);
        var blobName = rutaRelativa.Replace('\\', '/').TrimStart('/');
        var blobClient = container.GetBlobClient(blobName);

        if (!await blobClient.ExistsAsync(cancellationToken).ConfigureAwait(false))
        {
            throw new FileNotFoundException(
                $"No se encontró el blob de configuración: {blobName} en el contenedor {_opciones.NombreContenedor}.");
        }

        var response = await blobClient.DownloadContentAsync(cancellationToken).ConfigureAwait(false);
        var contenido = response.Value.Content.ToString();
        return contenido ?? string.Empty;
    }

    private async Task<BlobContainerClient> ObtenerContainerClientAsync(CancellationToken cancellationToken)
    {
        if (_containerClient != null)
        {
            return _containerClient;
        }

        await _semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_containerClient != null)
            {
                return _containerClient;
            }

            var connectionString = await _servicioKeyVault.ObtenerSecretoAsync(_opciones.NombreSecretoConnectionString)
                .ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    $"No se pudo obtener la connection string desde Key Vault. Secreto: {_opciones.NombreSecretoConnectionString}");
            }

            var blobServiceClient = new BlobServiceClient(connectionString);
            _containerClient = blobServiceClient.GetBlobContainerClient(_opciones.NombreContenedor);
            return _containerClient;
        }
        catch (Exception ex)
        {
            var mensaje = $"Error al obtener el cliente de Blob Storage para configuraciones de Nueva Venta. Contenedor: {_opciones.NombreContenedor}, Secreto: {_opciones.NombreSecretoConnectionString}.";
            throw new ErrorOperacionException(mensaje, ex);
        }
        finally
        {
            _semaphore.Release();
        }
    }
}
