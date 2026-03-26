namespace SaludSa.Compartido.Aplicacion.Contratos;

/// <summary>
/// Encapsula la respuesta de un repositorio para consultas que pueden ser paginadas o no.
/// El helper centralizado usará esta información para construir la respuesta API apropiada.
/// </summary>
/// <typeparam name="T">Tipo de elementos en la lista de datos</typeparam>
public class RespuestaConsultaRepositorio<T>
{
    /// <summary>
    /// Lista de datos obtenidos del repositorio
    /// </summary>
    public List<T> Datos { get; set; } = new();

    /// <summary>
    /// Total de registros encontrados (solo relevante cuando hay paginación)
    /// </summary>
    public int? TotalRegistros { get; set; }

    /// <summary>
    /// Página solicitada (null si no hay paginación)
    /// </summary>
    public int? Pagina { get; set; }

    /// <summary>
    /// Tamaño de página solicitado (null si no hay paginación)
    /// </summary>
    public int? TamanoPagina { get; set; }

    /// <summary>
    /// Indica si la consulta fue paginada
    /// </summary>
    public bool EsPaginada => Pagina.HasValue && TamanoPagina.HasValue;

    public RespuestaConsultaRepositorio()
    {
    }

    public RespuestaConsultaRepositorio(
        List<T> datos,
        int totalRegistros = 0,
        int? pagina = null,
        int? tamanoPagina = null)
    {
        Datos = datos ?? new List<T>();
        TotalRegistros = totalRegistros;
        Pagina = pagina;
        TamanoPagina = tamanoPagina;
    }

    /// <summary>
    /// Crea una respuesta para consulta paginada
    /// </summary>
    public static RespuestaConsultaRepositorio<T> ConPaginacion(
        List<T> datos,
        int totalRegistros,
        int pagina,
        int tamanoPagina)
    {
        return new RespuestaConsultaRepositorio<T>(datos, totalRegistros, pagina, tamanoPagina);
    }

    /// <summary>
    /// Crea una respuesta para consulta sin paginación
    /// </summary>
    public static RespuestaConsultaRepositorio<T> SinPaginacion(List<T> datos)
    {
        return new RespuestaConsultaRepositorio<T>(datos, datos?.Count ?? 0, null, null);
    }
}

