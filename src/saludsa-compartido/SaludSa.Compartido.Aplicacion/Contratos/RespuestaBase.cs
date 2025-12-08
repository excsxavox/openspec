namespace SaludSa.Compartido.Aplicacion.Contratos;

/// <summary>
/// Respuesta base para operaciones API
/// </summary>
public class RespuestaBase
{
    /// <summary>
    /// Indica si la operación fue exitosa
    /// </summary>
    public bool EsExitoso { get; set; }

    /// <summary>
    /// Mensaje general de la respuesta
    /// </summary>
    public string? Mensaje { get; set; }

    /// <summary>
    /// Timestamp de la respuesta
    /// </summary>
    public DateTime FechaRespuesta { get; set; } = DateTime.UtcNow;

    public RespuestaBase()
    {
    }

    public RespuestaBase(bool esExitoso, string? mensaje = null)
    {
        EsExitoso = esExitoso;
        Mensaje = mensaje;
    }
}

/// <summary>
/// Respuesta base con datos genéricos
/// </summary>
public class RespuestaBase<T> : RespuestaBase
{
    /// <summary>
    /// Datos de la respuesta
    /// </summary>
    public T? Datos { get; set; }

    public RespuestaBase()
    {
    }

    public RespuestaBase(T datos, bool esExitoso = true, string? mensaje = null) : base(esExitoso, mensaje)
    {
        Datos = datos;
    }
}
