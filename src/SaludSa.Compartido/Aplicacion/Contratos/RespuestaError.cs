namespace SaludSa.Compartido.Aplicacion.Contratos;

/// <summary>
/// Respuesta de error detallada
/// </summary>
public class RespuestaError : RespuestaBase
{
    /// <summary>
    /// Lista de errores de validación
    /// </summary>
    public List<ErrorDetalle> Errores { get; set; } = new();

    /// <summary>
    /// Código de error
    /// </summary>
    public string? CodigoError { get; set; }

    /// <summary>
    /// ID de traza para diagnóstico
    /// </summary>
    public string? IdTraza { get; set; }

    public RespuestaError()
    {
        EsExitoso = false;
    }

    public RespuestaError(string mensaje, string? codigoError = null) : base(false, mensaje)
    {
        CodigoError = codigoError;
    }

    public RespuestaError(List<ErrorDetalle> errores, string? codigoError = null) : base(false)
    {
        Errores = errores;
        CodigoError = codigoError;
    }
}

/// <summary>
/// Detalle de un error específico
/// </summary>
public class ErrorDetalle
{
    /// <summary>
    /// Campo relacionado al error
    /// </summary>
    public string? Campo { get; set; }

    /// <summary>
    /// Mensaje del error
    /// </summary>
    public string Mensaje { get; set; } = string.Empty;

    /// <summary>
    /// Código del error
    /// </summary>
    public string? Codigo { get; set; }

    public ErrorDetalle()
    {
    }

    public ErrorDetalle(string mensaje, string? campo = null, string? codigo = null)
    {
        Mensaje = mensaje;
        Campo = campo;
        Codigo = codigo;
    }
}
