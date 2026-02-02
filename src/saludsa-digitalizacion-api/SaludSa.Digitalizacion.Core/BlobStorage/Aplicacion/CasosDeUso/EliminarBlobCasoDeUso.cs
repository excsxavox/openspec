using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para eliminar un blob
/// </summary>
public class EliminarBlobCasoDeUso : IEliminarBlobCasoDeUso
{
    private readonly IBlobStorageRepositorio _repositorio;
    private readonly ILoggerPort _logger;

    public EliminarBlobCasoDeUso(
        IBlobStorageRepositorio repositorio,
        ILoggerPort logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Resultado<bool>> EjecutarAsync(
        EliminarBlobDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.Contenedor))
            {
                return Resultado<bool>.Fallo("El nombre del contenedor es requerido");
            }

            if (string.IsNullOrWhiteSpace(dto.NombreBlob))
            {
                return Resultado<bool>.Fallo("El nombre del blob es requerido");
            }

            // Verificar si el blob existe
            var existe = await _repositorio.ExisteAsync(dto.Contenedor, dto.NombreBlob, dto.NombreConexion, cancellationToken);
            if (!existe)
            {
                return Resultado<bool>.Fallo($"El blob '{dto.NombreBlob}' no existe en el contenedor '{dto.Contenedor}'");
            }

            // Eliminar el blob
            var eliminado = await _repositorio.EliminarAsync(
                dto.Contenedor,
                dto.NombreBlob,
                dto.NombreConexion,
                cancellationToken);

            if (!eliminado)
            {
                return Resultado<bool>.Fallo("No se pudo eliminar el blob");
            }

            return Resultado<bool>.Exito(true);
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error al eliminar blob",
                ex,
                new Dictionary<string, string>
                {
                    { "Contenedor", dto.Contenedor },
                    { "NombreBlob", dto.NombreBlob }
                });

            return Resultado<bool>.Fallo($"Error al eliminar el blob: {ex.Message}");
        }
    }
}
