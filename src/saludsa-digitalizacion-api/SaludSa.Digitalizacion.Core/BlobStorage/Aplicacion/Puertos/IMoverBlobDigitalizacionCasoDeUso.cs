using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;

namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para mover un blob entre carpetas de la estructura de digitalización.
/// </summary>
public interface IMoverBlobDigitalizacionCasoDeUso
{
    /// <summary>
    /// Ejecuta el movimiento validando carpetas de origen y destino y la ruta del archivo.
    /// </summary>
    Task<ResultadoMoverBlobDigitalizacion> EjecutarAsync(
        MoverBlobDigitalizacionDto dto,
        CancellationToken cancellationToken = default);
}
