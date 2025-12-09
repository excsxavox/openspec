namespace SaludSa.Compartido.Aplicacion.Contratos;

/// <summary>
/// Respuesta paginada genérica
/// </summary>
public class RespuestaPaginacion<T>
{
    /// <summary>
    /// Lista de elementos en la página actual
    /// </summary>
    public List<T> Elementos { get; set; } = new();

    /// <summary>
    /// Número de página actual
    /// </summary>
    public int NumeroPagina { get; set; }

    /// <summary>
    /// Tamaño de página
    /// </summary>
    public int TamanoPagina { get; set; }

    /// <summary>
    /// Total de registros
    /// </summary>
    public int TotalRegistros { get; set; }

    /// <summary>
    /// Total de páginas
    /// </summary>
    public int TotalPaginas => (int)Math.Ceiling(TotalRegistros / (double)TamanoPagina);

    /// <summary>
    /// Indica si hay página anterior
    /// </summary>
    public bool TienePaginaAnterior => NumeroPagina > 1;

    /// <summary>
    /// Indica si hay página siguiente
    /// </summary>
    public bool TienePaginaSiguiente => NumeroPagina < TotalPaginas;

    public RespuestaPaginacion(List<T> elementos, int totalRegistros, int numeroPagina, int tamanoPagina)
    {
        Elementos = elementos;
        TotalRegistros = totalRegistros;
        NumeroPagina = numeroPagina;
        TamanoPagina = tamanoPagina;
    }
}
