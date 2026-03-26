namespace SaludSa.Compartido.Aplicacion.Contratos;

/// <summary>
/// Solicitud base para operaciones con paginación
/// </summary>
public class SolicitudPaginacion
{
    private const int TAMANO_PAGINA_MAXIMO = 100;
    private const int TAMANO_PAGINA_PREDETERMINADO = 10;

    private int _tamanoPagina = TAMANO_PAGINA_PREDETERMINADO;
    private int _numeroPagina = 1;

    /// <summary>
    /// Número de página (inicia en 1)
    /// </summary>
    public int NumeroPagina
    {
        get => _numeroPagina;
        set => _numeroPagina = value < 1 ? 1 : value;
    }

    /// <summary>
    /// Tamaño de página (máximo 100)
    /// </summary>
    public int TamanoPagina
    {
        get => _tamanoPagina;
        set => _tamanoPagina = ObtenerTamanoPaginaValido(value);
    }

    private static int ObtenerTamanoPaginaValido(int value)
    {
        if (value > TAMANO_PAGINA_MAXIMO)
        {
            return TAMANO_PAGINA_MAXIMO;
        }

        if (value < 1)
        {
            return TAMANO_PAGINA_PREDETERMINADO;
        }

        return value;
    }

    /// <summary>
    /// Campo por el cual ordenar
    /// </summary>
    public string? CampoOrden { get; set; }

    /// <summary>
    /// Dirección de ordenamiento (asc/desc)
    /// </summary>
    public string DireccionOrden { get; set; } = "asc";

    /// <summary>
    /// Término de búsqueda general
    /// </summary>
    public string? TerminoBusqueda { get; set; }

    /// <summary>
    /// Calcula el número de registros a saltar
    /// </summary>
    public int Saltar => (NumeroPagina - 1) * TamanoPagina;
}
