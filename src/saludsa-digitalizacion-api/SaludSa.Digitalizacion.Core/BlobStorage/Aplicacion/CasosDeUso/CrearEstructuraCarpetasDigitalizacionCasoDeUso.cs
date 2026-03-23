using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Constantes;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Repositorios;

namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que crea en Blob Storage la estructura virtual ACTUALIZADOS, DESTINO y ELIMINADOS bajo una carpeta raíz.
/// </summary>
public class CrearEstructuraCarpetasDigitalizacionCasoDeUso : ICrearEstructuraCarpetasDigitalizacionCasoDeUso
{
    private static readonly string[] CarpetasEstandar =
    {
        EstructuraCarpetasDigitalizacionConstantes.CARPETA_ACTUALIZADOS,
        EstructuraCarpetasDigitalizacionConstantes.CARPETA_DESTINO,
        EstructuraCarpetasDigitalizacionConstantes.CARPETA_ELIMINADOS
    };

    private readonly IBlobStorageRepositorio _repositorio;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public CrearEstructuraCarpetasDigitalizacionCasoDeUso(
        IBlobStorageRepositorio repositorio,
        ILoggerPort logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<Resultado<CrearEstructuraCarpetasDigitalizacionResultadoDto>> EjecutarAsync(
        string nombreCarpetaRaiz,
        string? contenedor = null,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(nombreCarpetaRaiz))
        {
            return Resultado<CrearEstructuraCarpetasDigitalizacionResultadoDto>.Fallo(
                "El nombre de la carpeta raíz es requerido.");
        }

        var sanitizado = SanitizarNombreCarpetaRaiz(nombreCarpetaRaiz);
        if (string.IsNullOrWhiteSpace(sanitizado))
        {
            return Resultado<CrearEstructuraCarpetasDigitalizacionResultadoDto>.Fallo(
                "El nombre de la carpeta raíz no es válido tras sanitizar.");
        }

        var contenedorEfectivo = string.IsNullOrWhiteSpace(contenedor)
            ? EstructuraCarpetasDigitalizacionConstantes.CONTENEDOR_POR_DEFECTO
            : contenedor.Trim();

        var creadas = new List<string>();
        var existentes = new List<string>();

        try
        {
            foreach (var carpeta in CarpetasEstandar)
            {
                var nombreBlob = $"{sanitizado}/{carpeta}/{EstructuraCarpetasDigitalizacionConstantes.NOMBRE_MARCADOR_ESTRUCTURA}";

                var yaExiste = await _repositorio.ExisteAsync(
                    contenedorEfectivo,
                    nombreBlob,
                    nombreConexion,
                    cancellationToken);

                if (yaExiste)
                {
                    existentes.Add(nombreBlob);
                    continue;
                }

                var metadatos = new Dictionary<string, string>
                {
                    { "tipo", "marcador-estructura-digitalizacion" },
                    { "carpeta", carpeta }
                };

                await _repositorio.CrearAsync(
                    contenedorEfectivo,
                    nombreBlob,
                    Array.Empty<byte>(),
                    EstructuraCarpetasDigitalizacionConstantes.TIPO_CONTENIDO_MARCADOR,
                    metadatos,
                    nombreConexion,
                    cancellationToken);

                creadas.Add(nombreBlob);
            }

            var dto = new CrearEstructuraCarpetasDigitalizacionResultadoDto
            {
                NombreCarpetaRaizSanitizado = sanitizado,
                RutasMarcadoresCreadas = creadas,
                RutasMarcadoresExistentes = existentes
            };

            return Resultado<CrearEstructuraCarpetasDigitalizacionResultadoDto>.Exito(dto);
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error al crear estructura de carpetas de digitalización",
                ex,
                new Dictionary<string, string>
                {
                    { "Contenedor", contenedorEfectivo },
                    { "NombreCarpetaRaiz", sanitizado }
                });

            return Resultado<CrearEstructuraCarpetasDigitalizacionResultadoDto>.Fallo(
                $"Error al crear la estructura: {ex.Message}");
        }
    }

    private static string SanitizarNombreCarpetaRaiz(string nombre)
    {
        var recortado = nombre.Trim();
        var caracteresInvalidos = new[] { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };
        foreach (var caracter in caracteresInvalidos)
        {
            recortado = recortado.Replace(caracter, '_');
        }

        recortado = recortado.Trim();
        if (recortado.Length > EstructuraCarpetasDigitalizacionConstantes.LONGITUD_MAXIMA_NOMBRE_CARPETA_RAIZ)
        {
            recortado = recortado[..EstructuraCarpetasDigitalizacionConstantes.LONGITUD_MAXIMA_NOMBRE_CARPETA_RAIZ];
        }

        return recortado;
    }
}
