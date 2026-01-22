using SaludSa.BlobStorage.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.BlobStorage.Nucleo.BlobStorage.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para reemplazar un blob existente
/// </summary>
public interface IReemplazarBlobCasoDeUso
{
    Task<Resultado<BlobDto>> EjecutarAsync(
        ReemplazarBlobDto dto,
        CancellationToken cancellationToken = default);
}
