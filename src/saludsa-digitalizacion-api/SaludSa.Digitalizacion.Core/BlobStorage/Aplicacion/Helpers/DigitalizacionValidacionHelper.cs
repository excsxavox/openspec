using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Helpers;

/// <summary>
/// Helper para validaciones y construcción de DTOs comunes en casos de uso de Blob Storage
/// </summary>
public static class BlobStorageValidacionHelper
{
    /// <summary>
    /// Valida que el contenedor no esté vacío
    /// </summary>
    public static Resultado<T>? ValidarContenedor<T>(string contenedor) where T : class
    {
        if (string.IsNullOrWhiteSpace(contenedor))
        {
            return Resultado<T>.Fallo("El nombre del contenedor es requerido");
        }
        return null;
    }

    /// <summary>
    /// Valida que el nombre del blob no esté vacío
    /// </summary>
    public static Resultado<T>? ValidarNombreBlob<T>(string nombreBlob) where T : class
    {
        if (string.IsNullOrWhiteSpace(nombreBlob))
        {
            return Resultado<T>.Fallo("El nombre del blob es requerido");
        }
        return null;
    }

    /// <summary>
    /// Valida que el contenido del blob no esté vacío
    /// </summary>
    public static Resultado<T>? ValidarContenido<T>(byte[]? contenido) where T : class
    {
        if (contenido == null || contenido.Length == 0)
        {
            return Resultado<T>.Fallo("El contenido del blob no puede estar vacío");
        }
        return null;
    }

    /// <summary>
    /// Valida contenedor y nombre de blob
    /// </summary>
    public static Resultado<T>? ValidarContenedorYNombreBlob<T>(string contenedor, string nombreBlob) where T : class
    {
        var resultadoContenedor = ValidarContenedor<T>(contenedor);
        if (resultadoContenedor != null)
            return resultadoContenedor;

        var resultadoNombreBlob = ValidarNombreBlob<T>(nombreBlob);
        if (resultadoNombreBlob != null)
            return resultadoNombreBlob;

        return null;
    }

    /// <summary>
    /// Valida contenedor, nombre de blob y contenido
    /// </summary>
    public static Resultado<T>? ValidarBlobCompleto<T>(string contenedor, string nombreBlob, byte[]? contenido) where T : class
    {
        var resultadoContenedor = ValidarContenedor<T>(contenedor);
        if (resultadoContenedor != null)
            return resultadoContenedor;

        var resultadoNombreBlob = ValidarNombreBlob<T>(nombreBlob);
        if (resultadoNombreBlob != null)
            return resultadoNombreBlob;

        var resultadoContenido = ValidarContenido<T>(contenido);
        if (resultadoContenido != null)
            return resultadoContenido;

        return null;
    }

    /// <summary>
    /// Construye un BlobDto a partir de la información del blob
    /// </summary>
    public static BlobDto ConstruirBlobDto(
        string contenedor,
        string nombreBlob,
        string uri,
        BlobInfo informacion)
    {
        return new BlobDto
        {
            Contenedor = contenedor,
            NombreBlob = nombreBlob,
            Uri = uri,
            TipoContenido = informacion.TipoContenido,
            Tamanio = informacion.Tamanio,
            FechaModificacion = informacion.FechaModificacion,
            Metadatos = informacion.Metadatos
        };
    }
}
