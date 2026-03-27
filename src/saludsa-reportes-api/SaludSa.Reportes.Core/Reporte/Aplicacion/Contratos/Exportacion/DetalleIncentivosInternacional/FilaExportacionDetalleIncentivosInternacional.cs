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
        int totalPuntosGanados,
        int totalPuntosDigitalizados)
    {
        Identificacion = datosPersona.Identificacion;
        Nombre = datosPersona.Nombre;
        Cargo = datosPersona.Cargo;
        CodigoAgente = datosPersona.CodigoAgente;
        Ubicacion = datosPersona.Ubicacion;
        MetricasPorGrupoOrdenadas = metricasPorGrupoOrdenadas;
        TotalPuntosGanados = totalPuntosGanados;
        TotalPuntosDigitalizados = totalPuntosDigitalizados;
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

    /// <summary>Total de puntos ganados de la persona.</summary>
    public int TotalPuntosGanados { get; }

    /// <summary>Total de puntos digitalizados de la persona.</summary>
    public int TotalPuntosDigitalizados { get; }
}
