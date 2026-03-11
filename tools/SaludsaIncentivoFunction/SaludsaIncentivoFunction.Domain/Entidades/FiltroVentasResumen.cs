namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Parámetros de filtrado para la consulta de resumen de ventas.
/// </summary>
public class FiltroVentasResumen
{
    public Guid     IdCompania  { get; }
    public DateTime FechaInicio { get; }
    public DateTime FechaFin    { get; }
    public Guid?    IdVendedor  { get; }

    /// <summary>
    /// Lista de parámetros de incentivo para filtrar (opcional).
    /// Cada elemento agrupa Valor, Parametro, TipoParametro y CalculoExtra.
    /// </summary>
    public IReadOnlyList<ParametroIncentivoFiltro> Parametros { get; }

    public FiltroVentasResumen(
        Guid     idCompania,
        DateTime fechaInicio,
        DateTime fechaFin,
        Guid?    idVendedor = null,
        IEnumerable<ParametroIncentivoFiltro>? parametros = null)
    {
        if (idCompania == Guid.Empty)
            throw new ArgumentException("IdCompania es requerido.", nameof(idCompania));
        if (fechaInicio >= fechaFin)
            throw new ArgumentException("FechaInicio debe ser anterior a FechaFin.");

        IdCompania  = idCompania;
        FechaInicio = fechaInicio;
        FechaFin    = fechaFin;
        IdVendedor  = idVendedor;
        Parametros  = parametros != null
                      ? parametros.ToList().AsReadOnly()
                      : (IReadOnlyList<ParametroIncentivoFiltro>)Array.Empty<ParametroIncentivoFiltro>();
    }
}
