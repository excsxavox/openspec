using SaludSa.BlobStorage.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.BlobStorage.Nucleo.BlobStorage.Aplicacion.Puertos;
using SaludSa.BlobStorage.Nucleo.BlobStorage.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.BlobStorage.Nucleo.BlobStorage.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear un blob
/// </summary>
public class CrearBlobCasoDeUso : ICrearBlobCasoDeUso
{
    private readonly IBlobStorageRepositorio _repositorio;
    private readonly ILoggerPort _logger;

    public CrearBlobCasoDeUso(
        IBlobStorageRepositorio repositorio,
        ILoggerPort logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Resultado<BlobDto>> EjecutarAsync(
        CrearBlobDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.Contenedor))
            {
                return Resultado<BlobDto>.Fallo("El nombre del contenedor es requerido");
            }

            if (string.IsNullOrWhiteSpace(dto.NombreBlob))
            {
                return Resultado<BlobDto>.Fallo("El nombre del blob es requerido");
            }

            if (dto.Contenido == null || dto.Contenido.Length == 0)
            {
                return Resultado<BlobDto>.Fallo("El contenido del blob no puede estar vacío");
            }

            // Verificar si el blob ya existe
            var existe = await _repositorio.ExisteAsync(dto.Contenedor, dto.NombreBlob, dto.NombreConexion, cancellationToken);
            if (existe)
            {
                return Resultado<BlobDto>.Fallo($"El blob '{dto.NombreBlob}' ya existe en el contenedor '{dto.Contenedor}'. Use reemplazar en su lugar.");
            }

            // Crear el blob
            var uri = await _repositorio.CrearAsync(
                dto.Contenedor,
                dto.NombreBlob,
                dto.Contenido,
                dto.TipoContenido,
                dto.Metadatos,
                dto.NombreConexion,
                cancellationToken);

            // Obtener información del blob creado
            var informacion = await _repositorio.ObtenerInformacionAsync(
                dto.Contenedor,
                dto.NombreBlob,
                dto.NombreConexion,
                cancellationToken);

            if (informacion == null)
            {
                return Resultado<BlobDto>.Fallo("No se pudo obtener la información del blob creado");
            }

            var blobDto = new BlobDto
            {
                Contenedor = dto.Contenedor,
                NombreBlob = dto.NombreBlob,
                Uri = uri,
                TipoContenido = informacion.TipoContenido,
                Tamanio = informacion.Tamanio,
                FechaModificacion = informacion.FechaModificacion,
                Metadatos = informacion.Metadatos
            };

            return Resultado<BlobDto>.Exito(blobDto);
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error al crear blob",
                ex,
                new Dictionary<string, string>
                {
                    { "Contenedor", dto.Contenedor },
                    { "NombreBlob", dto.NombreBlob }
                });

            return Resultado<BlobDto>.Fallo($"Error al crear el blob: {ex.Message}");
        }
    }
}
