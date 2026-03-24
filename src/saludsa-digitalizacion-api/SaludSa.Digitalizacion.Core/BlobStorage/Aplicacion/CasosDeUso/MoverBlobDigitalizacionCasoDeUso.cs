using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Constantes;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Repositorios;

namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.CasosDeUso;

/// <summary>
/// Mueve un blob entre subcarpetas ACTUALIZADOS, DESTINO y ELIMINADOS bajo la misma raíz de sponsor.
/// </summary>
public class MoverBlobDigitalizacionCasoDeUso : IMoverBlobDigitalizacionCasoDeUso
{
    private static readonly HashSet<(string Origen, string Destino)> TransicionesPermitidas = new()
    {
        (EstructuraCarpetasDigitalizacionConstantes.CARPETA_DESTINO, EstructuraCarpetasDigitalizacionConstantes.CARPETA_ELIMINADOS),
        (EstructuraCarpetasDigitalizacionConstantes.CARPETA_ACTUALIZADOS, EstructuraCarpetasDigitalizacionConstantes.CARPETA_ELIMINADOS)
    };

    private readonly IBlobStorageRepositorio _repositorio;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public MoverBlobDigitalizacionCasoDeUso(
        IBlobStorageRepositorio repositorio,
        ILoggerPort logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<ResultadoMoverBlobDigitalizacion> EjecutarAsync(
        MoverBlobDigitalizacionDto dto,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.NombreCarpetaRaiz))
        {
            return ResultadoMoverBlobDigitalizacion.Fallo(
                "El nombre de la carpeta raíz es requerido.",
                MoverBlobDigitalizacionFalloCategoria.Validacion);
        }

        if (!TryResolverCarpetaEstandar(dto.CarpetaOrigen, out var carpetaOrigen))
        {
            return ResultadoMoverBlobDigitalizacion.Fallo(
                "La carpeta origen debe ser ACTUALIZADOS, DESTINO o ELIMINADOS.",
                MoverBlobDigitalizacionFalloCategoria.Validacion);
        }

        if (!TryResolverCarpetaEstandar(dto.CarpetaDestino, out var carpetaDestino))
        {
            return ResultadoMoverBlobDigitalizacion.Fallo(
                "La carpeta destino debe ser ACTUALIZADOS, DESTINO o ELIMINADOS.",
                MoverBlobDigitalizacionFalloCategoria.Validacion);
        }

        if (string.Equals(carpetaOrigen, carpetaDestino, StringComparison.Ordinal))
        {
            return ResultadoMoverBlobDigitalizacion.Fallo(
                "La carpeta origen y destino no pueden ser la misma.",
                MoverBlobDigitalizacionFalloCategoria.Validacion);
        }

        if (!TransicionesPermitidas.Contains((carpetaOrigen, carpetaDestino)))
        {
            return ResultadoMoverBlobDigitalizacion.Fallo(
                $"No está permitido mover de '{carpetaOrigen}' a '{carpetaDestino}'.",
                MoverBlobDigitalizacionFalloCategoria.Validacion);
        }

        if (!TryNormalizarRutaRelativaBlob(dto.RutaRelativaBlob, out var rutaNormalizada, out var mensajeRuta))
        {
            return ResultadoMoverBlobDigitalizacion.Fallo(
                mensajeRuta,
                MoverBlobDigitalizacionFalloCategoria.Validacion);
        }

        var raizSanitizada = EstructuraCarpetasDigitalizacionUtilidades.SanitizarNombreCarpetaRaiz(dto.NombreCarpetaRaiz);
        if (string.IsNullOrWhiteSpace(raizSanitizada))
        {
            return ResultadoMoverBlobDigitalizacion.Fallo(
                "El nombre de la carpeta raíz no es válido tras sanitizar.",
                MoverBlobDigitalizacionFalloCategoria.Validacion);
        }

        var contenedorEfectivo = string.IsNullOrWhiteSpace(dto.Contenedor)
            ? EstructuraCarpetasDigitalizacionConstantes.CONTENEDOR_POR_DEFECTO
            : dto.Contenedor.Trim();

        var nombreBlobOrigen = $"{raizSanitizada}/{carpetaOrigen}/{rutaNormalizada}";
        var nombreBlobDestino = $"{raizSanitizada}/{carpetaDestino}/{rutaNormalizada}";

        try
        {
            var existeOrigen = await _repositorio.ExisteAsync(
                contenedorEfectivo,
                nombreBlobOrigen,
                dto.NombreConexion,
                cancellationToken);

            if (!existeOrigen)
            {
                return ResultadoMoverBlobDigitalizacion.Fallo(
                    $"No existe el blob de origen '{nombreBlobOrigen}' en el contenedor '{contenedorEfectivo}'.",
                    MoverBlobDigitalizacionFalloCategoria.OrigenNoExiste);
            }

            var existeDestino = await _repositorio.ExisteAsync(
                contenedorEfectivo,
                nombreBlobDestino,
                dto.NombreConexion,
                cancellationToken);

            if (existeDestino)
            {
                return ResultadoMoverBlobDigitalizacion.Fallo(
                    $"Ya existe un blob en la ruta de destino '{nombreBlobDestino}'.",
                    MoverBlobDigitalizacionFalloCategoria.DestinoExiste);
            }

            var uriDestino = await _repositorio.MoverEnMismoContenedorAsync(
                contenedorEfectivo,
                nombreBlobOrigen,
                nombreBlobDestino,
                dto.NombreConexion,
                cancellationToken);

            return ResultadoMoverBlobDigitalizacion.Exito(
                new MoverBlobDigitalizacionResultadoDto
                {
                    Contenedor = contenedorEfectivo,
                    NombreBlobOrigen = nombreBlobOrigen,
                    NombreBlobDestino = nombreBlobDestino,
                    UriDestino = uriDestino
                },
                "Blob movido correctamente.");
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error al mover blob entre carpetas de digitalización",
                ex,
                new Dictionary<string, string>
                {
                    { "Contenedor", contenedorEfectivo },
                    { "NombreBlobOrigen", nombreBlobOrigen },
                    { "NombreBlobDestino", nombreBlobDestino }
                });

            return ResultadoMoverBlobDigitalizacion.Fallo(
                $"Error al mover el blob: {ex.Message}",
                MoverBlobDigitalizacionFalloCategoria.ErrorInterno);
        }
    }

    private static bool TryResolverCarpetaEstandar(string? valor, out string canonico)
    {
        canonico = string.Empty;
        if (string.IsNullOrWhiteSpace(valor))
        {
            return false;
        }

        var clave = valor.Trim().ToUpperInvariant();
        if (clave == EstructuraCarpetasDigitalizacionConstantes.CARPETA_ACTUALIZADOS)
        {
            canonico = EstructuraCarpetasDigitalizacionConstantes.CARPETA_ACTUALIZADOS;
            return true;
        }

        if (clave == EstructuraCarpetasDigitalizacionConstantes.CARPETA_DESTINO)
        {
            canonico = EstructuraCarpetasDigitalizacionConstantes.CARPETA_DESTINO;
            return true;
        }

        if (clave == EstructuraCarpetasDigitalizacionConstantes.CARPETA_ELIMINADOS)
        {
            canonico = EstructuraCarpetasDigitalizacionConstantes.CARPETA_ELIMINADOS;
            return true;
        }

        return false;
    }

    private static bool TryNormalizarRutaRelativaBlob(string? ruta, out string normalizada, out string mensajeError)
    {
        normalizada = string.Empty;
        mensajeError = string.Empty;

        if (string.IsNullOrWhiteSpace(ruta))
        {
            mensajeError = "La ruta relativa del blob es requerida.";
            return false;
        }

        var trabajo = ruta.Trim().Replace('\\', '/');
        if (trabajo.StartsWith('/'))
        {
            mensajeError = "La ruta relativa del blob no debe comenzar con '/'.";
            return false;
        }

        if (trabajo.Contains("..", StringComparison.Ordinal))
        {
            mensajeError = "La ruta relativa del blob no puede contener segmentos '..'.";
            return false;
        }

        var segmentos = trabajo.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segmentos.Length == 0)
        {
            mensajeError = "La ruta relativa del blob no es válida.";
            return false;
        }

        foreach (var segmento in segmentos)
        {
            if (segmento == "." || segmento == "..")
            {
                mensajeError = "La ruta relativa del blob contiene segmentos no permitidos.";
                return false;
            }

            if (string.Equals(
                    segmento,
                    EstructuraCarpetasDigitalizacionConstantes.NOMBRE_MARCADOR_ESTRUCTURA,
                    StringComparison.Ordinal))
            {
                mensajeError = "No se puede mover el marcador de estructura '.estructura'.";
                return false;
            }
        }

        normalizada = string.Join("/", segmentos);
        return true;
    }
}
