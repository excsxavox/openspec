namespace SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

/// <summary>
/// Puerto de salida para crear en Blob Storage una carpeta raíz con las subcarpetas estándar de digitalización.
/// </summary>
public interface ICrearEstructuraVirtualBlobDigitalizacionServicio
{
    /// <summary>
    /// Crea blobs marcador bajo <paramref name="nombreCarpetaRaizSanitizado"/> para ACTUALIZADOS, DESTINO y ELIMINADOS (idempotente si ya existen).
    /// </summary>
    /// <param name="nombreCarpetaRaizSanitizado">Nombre de carpeta raíz ya validado y sin caracteres de ruta inválidos.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Rutas relativas al contenedor de los marcadores creados y de los que ya existían.</returns>
    Task<CrearEstructuraVirtualBlobDigitalizacionSalida> CrearEstructuraAsync(
        string nombreCarpetaRaizSanitizado,
        CancellationToken cancellationToken = default);
}
