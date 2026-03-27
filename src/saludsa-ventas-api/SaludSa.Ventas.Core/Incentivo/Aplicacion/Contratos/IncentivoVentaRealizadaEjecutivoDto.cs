namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Detalle por ejecutivo/agencia para la vista «Ventas realizadas» dentro de una fila mensual de incentivos por agencia.
/// Se expone dentro de <see cref="IncentivoVentasMesLineaDto.DetalleEjecutivo"/> cuando el cliente envía filtro de agencia o <c>idLugar</c>.
/// </summary>
public class IncentivoVentaRealizadaEjecutivoDto
{
    /// <summary>Identificador del vendedor en Nexsa.</summary>
    public Guid IdVendedor { get; set; }

    /// <summary>Número de identificación del vendedor (p. ej. cédula).</summary>
    public string? IdentificacionVendedor { get; set; }

    /// <summary>Nombre completo del vendedor.</summary>
    public string? NombreVendedor { get; set; }

    /// <summary>Código de perfil en zonificación (p. ej. VENDEDOR).</summary>
    public string? Perfil { get; set; }

    /// <summary>Identificador del lugar (agencia/sucursal).</summary>
    public Guid IdLugar { get; set; }

    /// <summary>Nombre del lugar para UI.</summary>
    public string? NombreAgencia { get; set; }

    /// <summary>Inicio de vigencia de la asignación en zonificación, si aplica.</summary>
    public DateTime? ZonificacionVigenciaDesde { get; set; }

    /// <summary>Fin de vigencia de la asignación en zonificación, si aplica.</summary>
    public DateTime? ZonificacionVigenciaHasta { get; set; }

    /// <summary>Puntos vendidos (período/mes de la fila).</summary>
    public decimal PuntosVendidos { get; set; }

    /// <summary>Puntos no cobrados.</summary>
    public decimal PuntosNoCobrados { get; set; }

    /// <summary>Puntos cobrados en el mes.</summary>
    public decimal PuntosCobrados { get; set; }

    /// <summary>Puntos por cobros de ventas de meses anteriores liquidados en el mes.</summary>
    public decimal PuntosCobradosMesesAnteriores { get; set; }

    /// <summary>Puntos no digitalizados (ventas con métrica y sin código de digitalización).</summary>
    public decimal PuntosNoDigitalizados { get; set; }
}
