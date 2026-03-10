namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Parámetros de filtrado para la consulta de resumen de ventas.
/// </summary>
public class FiltroVentasResumen
{
    public Guid      IdCompania    { get; }
    public DateTime  FechaInicio   { get; }
    public DateTime  FechaFin      { get; }
    public Guid?     IdVendedor    { get; }

    /// <summary>
    /// Valor del parámetro de incentivo (Incentivos.IncentivoParametros.Valor). Opcional.
    /// </summary>
    public string?   Valor         { get; }

    /// <summary>
    /// Nombre del parámetro de incentivo (Incentivos.IncentivoParametros.Parametro). Opcional.
    /// </summary>
    public string?   Parametro     { get; }

    /// <summary>
    /// Tipo del parámetro de incentivo (Incentivos.IncentivoParametros.TipoParametro). Opcional.
    /// </summary>
    public string?   TipoParametro { get; }

    /// <summary>
    /// Información de cálculo extra (Incentivos.IncentivoParametros.CalculoExtra). Opcional.
    /// </summary>
    public string?   CalculoExtra  { get; }

    public FiltroVentasResumen(
        Guid      idCompania,
        DateTime  fechaInicio,
        DateTime  fechaFin,
        Guid?     idVendedor    = null,
        string?   valor         = null,
        string?   parametro     = null,
        string?   tipoParametro = null,
        string?   calculoExtra  = null)
    {
        if (idCompania == Guid.Empty)
            throw new ArgumentException("IdCompania es requerido.", nameof(idCompania));
        if (fechaInicio >= fechaFin)
            throw new ArgumentException("FechaInicio debe ser anterior a FechaFin.");

        IdCompania    = idCompania;
        FechaInicio   = fechaInicio;
        FechaFin      = fechaFin;
        IdVendedor    = idVendedor;
        Valor         = valor;
        Parametro     = parametro;
        TipoParametro = tipoParametro;
        CalculoExtra  = calculoExtra;
    }
}
