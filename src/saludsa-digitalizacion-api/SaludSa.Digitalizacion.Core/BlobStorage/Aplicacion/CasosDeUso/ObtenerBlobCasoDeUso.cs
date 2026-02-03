using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Helpers;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un blob
/// </summary>
public class ObtenerBlobCasoDeUso : IObtenerBlobCasoDeUso
{
    private readonly IBlobStorageRepositorio _repositorio;
    private readonly ILoggerPort _logger;

    public ObtenerBlobCasoDeUso(
        IBlobStorageRepositorio repositorio,
        ILoggerPort logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Resultado<ObtenerBlobDto>> EjecutarAsync(
        string contenedor,
        string nombreBlob,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var validacion = BlobStorageValidacionHelper.ValidarContenedorYNombreBlob<ObtenerBlobDto>(
                contenedor, nombreBlob);
            if (validacion != null)
            {
                return validacion;
            }

            // Verificar si el blob existe
            var existe = await _repositorio.ExisteAsync(contenedor, nombreBlob, nombreConexion, cancellationToken);
            if (!existe)
            {
                return Resultado<ObtenerBlobDto>.Fallo($"El blob '{nombreBlob}' no existe en el contenedor '{contenedor}'");
            }

            // Obtener contenido e información del blob
            var contenido = await _repositorio.ObtenerContenidoAsync(contenedor, nombreBlob, nombreConexion, cancellationToken);
            var informacion = await _repositorio.ObtenerInformacionAsync(contenedor, nombreBlob, nombreConexion, cancellationToken);

            if (contenido == null || informacion == null)
            {
                return Resultado<ObtenerBlobDto>.Fallo("No se pudo obtener el blob");
            }

            var blobDto = new ObtenerBlobDto
            {
                Contenedor = contenedor,
                NombreBlob = nombreBlob,
                Contenido = contenido,
                Informacion = BlobStorageValidacionHelper.ConstruirBlobDto(
                    contenedor, nombreBlob, informacion.Uri, informacion)
            };

            return Resultado<ObtenerBlobDto>.Exito(blobDto);
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error al obtener blob",
                ex,
                new Dictionary<string, string>
                {
                    { "Contenedor", contenedor },
                    { "NombreBlob", nombreBlob }
                });

            return Resultado<ObtenerBlobDto>.Fallo($"Error al obtener el blob: {ex.Message}");
        }
    }
}
