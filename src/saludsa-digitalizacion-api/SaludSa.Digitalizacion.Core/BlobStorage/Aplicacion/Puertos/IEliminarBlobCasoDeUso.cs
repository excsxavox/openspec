using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para eliminar un blob
/// </summary>
public interface IEliminarBlobCasoDeUso
{
    Task<Resultado<bool>> EjecutarAsync(
        EliminarBlobDto dto,
        CancellationToken cancellationToken = default);
}
