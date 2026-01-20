using SaludSa.BlobStorage.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.BlobStorage.Nucleo.BlobStorage.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener un blob
/// </summary>
public interface IObtenerBlobCasoDeUso
{
    Task<Resultado<ObtenerBlobDto>> EjecutarAsync(
        string contenedor,
        string nombreBlob,
        CancellationToken cancellationToken = default);
}
