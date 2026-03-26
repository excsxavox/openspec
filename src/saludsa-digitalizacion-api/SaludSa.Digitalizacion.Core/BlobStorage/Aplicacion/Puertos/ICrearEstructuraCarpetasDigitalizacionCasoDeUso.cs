using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;

namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para crear la estructura de carpetas virtuales de digitalización.
/// </summary>
public interface ICrearEstructuraCarpetasDigitalizacionCasoDeUso
{
    /// <summary>
    /// Crea blobs marcador bajo la raíz indicada para ACTUALIZADOS, DESTINO y ELIMINADOS (idempotente).
    /// </summary>
    Task<Resultado<CrearEstructuraCarpetasDigitalizacionResultadoDto>> EjecutarAsync(
        string nombreCarpetaRaiz,
        string? contenedor = null,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default);
}
