using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Digitalizacion.Core.Dominio.Entidades;

/// <summary>
/// Entidad que representa un documento digitalizado
/// </summary>
public class DocumentoDigitalizacion : EntidadAuditable
{
    /// <summary>
    /// ID único del documento
    /// </summary>
    public Guid IdDocumento { get; private set; }

    /// <summary>
    /// ID del registro al que pertenece
    /// </summary>
    public Guid IdRegistro { get; private set; }

    /// <summary>
    /// Nombre del archivo original
    /// </summary>
    public string NombreArchivo { get; private set; } = string.Empty;

    /// <summary>
    /// Ruta de almacenamiento del archivo
    /// </summary>
    public string RutaArchivo { get; private set; } = string.Empty;

    /// <summary>
    /// Tipo MIME del archivo
    /// </summary>
    public string TipoMime { get; private set; } = string.Empty;

    /// <summary>
    /// Tamaño del archivo en bytes
    /// </summary>
    public long TamañoBytes { get; private set; }

    /// <summary>
    /// Extensión del archivo
    /// </summary>
    public string Extension { get; private set; } = string.Empty;

    /// <summary>
    /// Fecha de carga del documento
    /// </summary>
    public DateTime FechaCarga { get; private set; }

    /// <summary>
    /// Indica si el documento está activo
    /// </summary>
    public new bool Activo { get; private set; } = true;

    /// <summary>
    /// Navegación: Registro al que pertenece
    /// </summary>
    public RegistroDigitalizacion Registro { get; private set; } = null!;

    private DocumentoDigitalizacion() { }

    public DocumentoDigitalizacion(
        Guid idRegistro,
        string nombreArchivo,
        string rutaArchivo,
        string tipoMime,
        long tamañoBytes,
        string extension)
    {
        IdDocumento = Guid.NewGuid();
        IdRegistro = idRegistro;
        NombreArchivo = nombreArchivo;
        RutaArchivo = rutaArchivo;
        TipoMime = tipoMime;
        TamañoBytes = tamañoBytes;
        Extension = extension;
        FechaCarga = DateTime.UtcNow;
        Activo = true;
        FechaCreacion = DateTime.UtcNow;
        UsuarioCreacion = "sistema";
    }

    /// <summary>
    /// Marca el documento como eliminado
    /// </summary>
    public void Eliminar(string usuario)
    {
        Activo = false;
        FechaModificacion = DateTime.UtcNow;
        UsuarioModificacion = usuario;
    }
}
