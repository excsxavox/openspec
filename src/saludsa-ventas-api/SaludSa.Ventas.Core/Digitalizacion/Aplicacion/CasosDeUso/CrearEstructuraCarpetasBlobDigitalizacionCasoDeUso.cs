using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Constantes;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que orquesta la creación idempotente de la estructura virtual ACTUALIZADOS / DESTINO / ELIMINADOS en Blob Storage.
/// </summary>
public class CrearEstructuraCarpetasBlobDigitalizacionCasoDeUso : ICrearEstructuraCarpetasBlobDigitalizacionCasoDeUso
{
    private readonly ICrearEstructuraVirtualBlobDigitalizacionServicio _servicioEstructuraBlob;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    /// <param name="servicioEstructuraBlob">Servicio de infraestructura que escribe en Blob vía API de digitalización.</param>
    /// <param name="loggerEventGrid">Logger para errores.</param>
    public CrearEstructuraCarpetasBlobDigitalizacionCasoDeUso(
        ICrearEstructuraVirtualBlobDigitalizacionServicio servicioEstructuraBlob,
        ILoggerPort loggerEventGrid)
    {
        _servicioEstructuraBlob = servicioEstructuraBlob ?? throw new ArgumentNullException(nameof(servicioEstructuraBlob));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<Resultado<CrearEstructuraCarpetasBlobDigitalizacionResponse>> EjecutarAsync(
        CrearEstructuraCarpetasBlobDigitalizacionRequest solicitud,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(solicitud.NombreCarpetaRaiz))
        {
            return Resultado<CrearEstructuraCarpetasBlobDigitalizacionResponse>.Fallo(
                "El nombre de la carpeta raíz es requerido.");
        }

        var sanitizado = SanitizarNombreCarpetaRaiz(solicitud.NombreCarpetaRaiz);
        if (string.IsNullOrWhiteSpace(sanitizado))
        {
            return Resultado<CrearEstructuraCarpetasBlobDigitalizacionResponse>.Fallo(
                "El nombre de la carpeta raíz no es válido tras sanitizar.");
        }

        try
        {
            var salida = await _servicioEstructuraBlob.CrearEstructuraAsync(sanitizado, cancellationToken);
            var respuesta = new CrearEstructuraCarpetasBlobDigitalizacionResponse(
                sanitizado,
                salida.RutasMarcadoresCreadas,
                salida.RutasMarcadoresExistentes);
            return Resultado<CrearEstructuraCarpetasBlobDigitalizacionResponse>.Exito(respuesta);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear estructura de carpetas de digitalización en Blob Storage", ex);
            var mensajeUsuario = ex is ErrorOperacionException eop
                ? eop.Message
                : "No se pudo crear la estructura de carpetas en el almacenamiento.";
            return Resultado<CrearEstructuraCarpetasBlobDigitalizacionResponse>.Fallo(mensajeUsuario);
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
        if (recortado.Length > EstructuraBlobDigitalizacionConstantes.LONGITUD_MAXIMA_NOMBRE_CARPETA_RAIZ)
        {
            recortado = recortado[..EstructuraBlobDigitalizacionConstantes.LONGITUD_MAXIMA_NOMBRE_CARPETA_RAIZ];
        }

        return recortado;
    }
}
