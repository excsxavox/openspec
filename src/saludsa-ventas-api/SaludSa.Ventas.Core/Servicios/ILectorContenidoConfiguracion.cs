namespace SaludSa.Ventas.Core.Servicios;

/// <summary>
/// Puerto para obtener el contenido de archivos de configuración (por ejemplo JSON de NuevaVenta).
/// Permite implementaciones desde disco local o desde Azure Blob Storage.
/// </summary>
public interface ILectorContenidoConfiguracion
{
    /// <summary>
    /// Obtiene el contenido de un archivo de configuración por ruta relativa.
    /// </summary>
    /// <param name="rutaRelativa">Ruta lógica del archivo, ej: "NuevaVenta/consultar-cliente-config.json", "NuevaVenta/formularios/datos-bien.json".</param>
    /// <param name="codigoParametrizacion">Código de parametrización (ej: "AGENCIA CARD"). Si se indica, se usa para consultar ParametrizacionVentana en lugar de derivar desde la ruta. Opcional.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Contenido del archivo como texto.</returns>
    /// <exception cref="FileNotFoundException">Cuando el archivo no existe en el origen configurado.</exception>
    Task<string> ObtenerContenidoAsync(string rutaRelativa, string? codigoParametrizacion = null, CancellationToken cancellationToken = default);
}
