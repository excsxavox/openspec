using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para crear un blob
/// </summary>
public interface ICrearBlobCasoDeUso
{
    Task<Resultado<BlobDto>> EjecutarAsync(
        CrearBlobDto dto,
        CancellationToken cancellationToken = default);
}
