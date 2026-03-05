using Microsoft.Extensions.Hosting;
using SaludSa.Ventas.Core.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Lee archivos de configuración desde el sistema de archivos local (carpeta Configuraciones del proyecto).
/// </summary>
public class LectorContenidoConfiguracionLocal : ILectorContenidoConfiguracion
{
    private const string CarpetaBase = "Configuraciones";
    private readonly IHostEnvironment _hostEnvironment;

    /// <summary>
    /// Inicializa el lector con el entorno de la aplicación para resolver rutas.
    /// </summary>
    public LectorContenidoConfiguracionLocal(IHostEnvironment hostEnvironment)
    {
        _hostEnvironment = hostEnvironment ?? throw new ArgumentNullException(nameof(hostEnvironment));
    }

    /// <inheritdoc />
    public Task<string> ObtenerContenidoAsync(string rutaRelativa, string? codigoParametrizacion = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rutaRelativa))
        {
            throw new ArgumentException("La ruta relativa no puede ser nula o vacía.", nameof(rutaRelativa));
        }

        var rutaCompleta = ObtenerRutaCompleta(rutaRelativa);
        if (!File.Exists(rutaCompleta))
        {
            throw new FileNotFoundException($"No se encontró el archivo de configuración: {rutaRelativa}. Ruta buscada: {rutaCompleta}");
        }

        var contenido = File.ReadAllText(rutaCompleta);
        return Task.FromResult(contenido);
    }

    private string ObtenerRutaCompleta(string rutaRelativa)
    {
        // Ruta relativa ya incluye "NuevaVenta/..." o "NuevaVenta/formularios/..."
        var partes = new List<string> { _hostEnvironment.ContentRootPath, CarpetaBase };
        partes.AddRange(rutaRelativa.Split('/', StringSplitOptions.RemoveEmptyEntries));
        var rutaEjecucion = Path.Combine(partes.ToArray());

        if (File.Exists(rutaEjecucion))
        {
            return rutaEjecucion;
        }

        var rutaAplicacion = Path.Combine(AppContext.BaseDirectory, CarpetaBase, rutaRelativa.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(rutaAplicacion))
        {
            return rutaAplicacion;
        }

        var partesProyecto = new List<string> { _hostEnvironment.ContentRootPath, "..", "..", "..", "SaludSa.Ventas.Api", CarpetaBase };
        partesProyecto.AddRange(rutaRelativa.Split('/', StringSplitOptions.RemoveEmptyEntries));
        var rutaProyecto = Path.GetFullPath(Path.Combine(partesProyecto.ToArray()));
        if (File.Exists(rutaProyecto))
        {
            return rutaProyecto;
        }

        throw new FileNotFoundException(
            $"No se encontró el archivo de configuración: {rutaRelativa}. Buscado en: {rutaEjecucion}, {rutaAplicacion}, {rutaProyecto}");
    }
}
