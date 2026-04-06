namespace Reportes.Aplicacion.Contratos;

/// <summary>
/// Una fila del Excel de detalle internacional alineada con una persona del listado y el detalle por plan.
/// </summary>
public sealed class FilaExportacionDetalleIncentivosInternacional
{
    /// <summary>Inicializa la fila de exportación.</summary>
    public FilaExportacionDetalleIncentivosInternacional(
        DatosPersonaFilaDetalleIncentivosInternacional datosPersona,
        List<MetricasGrupoProductoDetalleExportacion> metricasPorGrupoOrdenadas,
        int totalPuntosGanadosDigitalizados,
        string textoCumplimientoEstandarDigitalizados,
        decimal incentivosMonetarios)
    {
        Identificacion = datosPersona.Identificacion;
        Nombre = datosPersona.Nombre;
        Cargo = datosPersona.Cargo;
        CodigoAgente = datosPersona.CodigoAgente;
        Ubicacion = datosPersona.Ubicacion;
        MetricasPorGrupoOrdenadas = metricasPorGrupoOrdenadas;
        TotalPuntosGanadosDigitalizados = totalPuntosGanadosDigitalizados;
        TextoCumplimientoEstandarDigitalizados = textoCumplimientoEstandarDigitalizados;
        IncentivosMonetarios = incentivosMonetarios;
    }

    /// <summary>Identificación de la persona.</summary>
    public string Identificacion { get; }

    /// <summary>Nombre completo.</summary>
    public string Nombre { get; }

    /// <summary>Cargo o perfil.</summary>
    public string Cargo { get; }

    /// <summary>Código de agente u otro identificador operativo.</summary>
    public string CodigoAgente { get; }

    /// <summary>Ubicación o agencias.</summary>
    public string Ubicacion { get; }

    /// <summary>Métricas en el mismo orden que <see cref="ColumnaGrupoCatalogoInternacional"/>.</summary>
    public List<MetricasGrupoProductoDetalleExportacion> MetricasPorGrupoOrdenadas { get; }

    /// <summary>Suma de puntos por bloque de producto: ventas cobradas y digitalizadas × multiplicador de cada columna.</summary>
    public int TotalPuntosGanadosDigitalizados { get; }

    /// <summary>Texto de cumplimiento (p. ej. propiedad <c>cumple</c> o equivalentes en el JSON del detalle o listado).</summary>
    public string TextoCumplimientoEstandarDigitalizados { get; }

    /// <summary>Comisión o incentivo monetario (p. ej. <c>comision</c> o <c>incentivosMonetarios</c> en el JSON).</summary>
    public decimal IncentivosMonetarios { get; }
}
