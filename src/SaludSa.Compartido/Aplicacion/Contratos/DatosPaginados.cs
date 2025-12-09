namespace SaludSa.Compartido.Aplicacion.Contratos;

/// <summary>
/// Estructura genérica para datos paginados en respuestas API
/// </summary>
/// <typeparam name="T">Tipo de elementos en la lista de datos</typeparam>
public class DatosPaginados<T>
{
    /// <summary>
    /// Lista de datos de la página actual
    /// </summary>
    public List<T> Datos { get; set; } = new();

    /// <summary>
    /// Información de paginación
    /// </summary>
    public InformacionPaginacion Paginado { get; set; } = new();

    public DatosPaginados()
    {
    }

    public DatosPaginados(List<T> datos, InformacionPaginacion paginado)
    {
        Datos = datos ?? new List<T>();
        Paginado = paginado ?? new InformacionPaginacion();
    }
}

/// <summary>
/// Información de paginación estándar
/// </summary>
public class InformacionPaginacion
{
    /// <summary>
    /// Total de registros encontrados
    /// </summary>
    public int TotalRegistros { get; set; }

    /// <summary>
    /// Página actual (inicia en 1)
    /// </summary>
    public int PaginaActual { get; set; }

    /// <summary>
    /// Tamaño de página (cantidad de registros por página)
    /// </summary>
    public int TamanoPagina { get; set; }

    /// <summary>
    /// Total de páginas disponibles
    /// </summary>
    public int TotalPaginas { get; set; }

    public InformacionPaginacion()
    {
    }

    public InformacionPaginacion(int totalRegistros, int paginaActual, int tamanoPagina, int totalPaginas)
    {
        TotalRegistros = totalRegistros;
        PaginaActual = paginaActual;
        TamanoPagina = tamanoPagina;
        TotalPaginas = totalPaginas;
    }
}

