namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;

/// <summary>
/// Resultado de la operación de mover blob entre carpetas de digitalización.
/// </summary>
public sealed class ResultadoMoverBlobDigitalizacion
{
    private ResultadoMoverBlobDigitalizacion(
        bool esExitoso,
        MoverBlobDigitalizacionResultadoDto? valor,
        string mensaje,
        MoverBlobDigitalizacionFalloCategoria? categoriaFallo)
    {
        EsExitoso = esExitoso;
        Valor = valor;
        Mensaje = mensaje;
        CategoriaFallo = categoriaFallo;
    }

    /// <summary>
    /// Indica si la operación terminó correctamente.
    /// </summary>
    public bool EsExitoso { get; }

    /// <summary>
    /// Datos del movimiento cuando <see cref="EsExitoso"/> es verdadero.
    /// </summary>
    public MoverBlobDigitalizacionResultadoDto? Valor { get; }

    /// <summary>
    /// Mensaje descriptivo (éxito o error).
    /// </summary>
    public string Mensaje { get; }

    /// <summary>
    /// Categoría del fallo cuando <see cref="EsExitoso"/> es falso.
    /// </summary>
    public MoverBlobDigitalizacionFalloCategoria? CategoriaFallo { get; }

    /// <summary>
    /// Crea un resultado exitoso.
    /// </summary>
    public static ResultadoMoverBlobDigitalizacion Exito(
        MoverBlobDigitalizacionResultadoDto valor,
        string mensaje) =>
        new(true, valor, mensaje, null);

    /// <summary>
    /// Crea un resultado fallido.
    /// </summary>
    public static ResultadoMoverBlobDigitalizacion Fallo(
        string mensaje,
        MoverBlobDigitalizacionFalloCategoria categoria) =>
        new(false, null, mensaje, categoria);
}
