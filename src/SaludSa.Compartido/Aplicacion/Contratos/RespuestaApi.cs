namespace SaludSa.Compartido.Aplicacion.Contratos;

/// <summary>
/// Estructura estándar de respuesta para todas las APIs del monorepo
/// </summary>
/// <typeparam name="T">Tipo de datos que contiene la respuesta</typeparam>
public class RespuestaApi<T>
{
    /// <summary>
    /// Datos procesados por el API
    /// </summary>
    public T? Data { get; set; }

    /// <summary>
    /// Información del resultado de la operación
    /// </summary>
    public ResultadoOperacion Resultado { get; set; } = new();

    public RespuestaApi()
    {
    }

    public RespuestaApi(T? data, int codigo = 200, string mensaje = "Operación exitosa", List<string>? detalle = null)
    {
        Data = data;
        Resultado = new ResultadoOperacion
        {
            Codigo = codigo,
            Mensaje = mensaje,
            Detalle = detalle ?? new List<string>()
        };
    }

    /// <summary>
    /// Crea una respuesta exitosa
    /// </summary>
    public static RespuestaApi<T> Exito(T data, string mensaje = "Operación exitosa")
    {
        return new RespuestaApi<T>(data, 200, mensaje);
    }

    /// <summary>
    /// Crea una respuesta de error
    /// </summary>
    public static RespuestaApi<T> Error(int codigo, string mensaje, List<string>? detalle)
    {
        return new RespuestaApi<T>(default, codigo, mensaje, detalle);
    }

    /// <summary>
    /// Crea una respuesta de error con un solo detalle
    /// </summary>
    public static RespuestaApi<T> Error(int codigo, string mensaje, string detalle)
    {
        return new RespuestaApi<T>(default, codigo, mensaje, new List<string> { detalle });
    }
}

/// <summary>
/// Información del resultado de la operación
/// </summary>
public class ResultadoOperacion
{
    /// <summary>
    /// Código de estado HTTP o código de error
    /// </summary>
    public int Codigo { get; set; }

    /// <summary>
    /// Mensaje de negocio que describe el resultado
    /// </summary>
    public string Mensaje { get; set; } = string.Empty;

    /// <summary>
    /// Lista de mensajes de error técnicos (si los hay)
    /// </summary>
    public List<string> Detalle { get; set; } = new();

    /// <summary>
    /// Descripción técnica adicional del error (p. ej. mensaje de excepción en entorno de depuración).
    /// Opcional; puede ser null si no aplica.
    /// </summary>
    public string? Descripcion { get; set; }
}

/// <summary>
/// Respuesta API sin datos (para operaciones que no retornan datos)
/// </summary>
public class RespuestaApi : RespuestaApi<object>
{
    public RespuestaApi() : base()
    {
    }

    public RespuestaApi(int codigo = 200, string mensaje = "Operación exitosa", List<string>? detalle = null)
        : base(null, codigo, mensaje, detalle)
    {
    }

    /// <summary>
    /// Crea una respuesta exitosa sin datos
    /// </summary>
    public static RespuestaApi Exito(string mensaje = "Operación exitosa")
    {
        return new RespuestaApi(200, mensaje);
    }

    /// <summary>
    /// Crea una respuesta de error sin datos
    /// </summary>
    public static new RespuestaApi Error(int codigo, string mensaje, List<string>? detalle)
    {
        return new RespuestaApi(codigo, mensaje, detalle);
    }

    /// <summary>
    /// Crea una respuesta de error sin datos con un solo detalle
    /// </summary>
    public static new RespuestaApi Error(int codigo, string mensaje, string detalle)
    {
        return new RespuestaApi(codigo, mensaje, new List<string> { detalle });
    }

    /// <summary>
    /// Crea una respuesta de error sin datos con detalle y descripción opcional.
    /// </summary>
    /// <param name="codigo">Código de estado HTTP o de error.</param>
    /// <param name="mensaje">Mensaje de negocio.</param>
    /// <param name="detalle">Lista de detalles técnicos (p. ej. código de error, trace id).</param>
    /// <param name="descripcion">Descripción técnica adicional (p. ej. mensaje de excepción).</param>
    public static new RespuestaApi Error(int codigo, string mensaje, List<string>? detalle, string? descripcion)
    {
        var respuesta = new RespuestaApi(codigo, mensaje, detalle);
        respuesta.Resultado.Descripcion = descripcion;
        return respuesta;
    }
}

