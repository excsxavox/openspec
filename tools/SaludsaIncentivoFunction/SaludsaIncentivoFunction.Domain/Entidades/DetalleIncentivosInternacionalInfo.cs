namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Resultado del detalle de incentivos Internacional: por usuario de zonificación (COMISIONA o VENDEDOR, con filas en cero si no hubo ventas) o por gerente de agencia (GERENTE).
/// Cuando codigoPerfil incluye GERENTE: una fila por gerente con IdVendedor = IdGerente; puntos = promedio (COMISIONA+VENDEDOR mismo IdLugar que el gerente en el período) + puntos propios del gerente; <see cref="NumeroVendedores"/> = cantidad de asesores en ese denominador.
/// </summary>
public class DetalleIncentivosInternacionalInfo
{
    /// <summary>Identificador del vendedor (asesor) o del gerente cuando codigoPerfil = GERENTE.</summary>
    public Guid IdVendedor { get; init; }

    /// <summary>Puntos por ventas del período cobradas (FechaVenta en [fechaInicio, fechaFin) y existentes en primera cuota).</summary>
    public int PuntosGanados { get; init; }

    /// <summary>Puntos por ventas de meses anteriores cuya primera cuota se cobró en el período (CMP_FECHA_PAGADA en [fechaInicio, fechaFin)).</summary>
    public int PuntosCobradosMesesAnteriores { get; init; }

    /// <summary>Total de puntos en el período (PuntosGanados + PuntosCobradosMesesAnteriores). Solo ventas cobradas. Mapeable a TotalPuntosNexsa en la regla.</summary>
    public int TotalPuntos { get; init; }

    /// <summary>Total de puntos por ventas cobradas y digitalizadas (al menos un documento con CodigoDigitalizacion no null ni vacío). Para cumplimiento/regla.</summary>
    public int TotalPuntosDigitalizados { get; init; }

    /// <summary>
    /// Identificadores de lugar separados por coma (mismo orden que el agregado de ventas).
    /// </summary>
    public string? IdLugaresConcatenados { get; init; }

    /// <summary>
    /// Lugares con fechas de vigencia en <c>ZonificacionVenta</c> alineadas al orden de <see cref="IdLugaresConcatenados"/>; vacío si no hay lugares o no aplica.
    /// </summary>
    public IReadOnlyList<LugarVigenciaZonificacionInternacional> LugaresConVigenciaZonificacion { get; init; } =
        Array.Empty<LugarVigenciaZonificacionInternacional>();

    /// <summary>Cantidad de asesores (COMISIONA o VENDEDOR, mismo lugar que el gerente) usada como denominador del promedio; solo cuando el informe es por gerente.</summary>
    public int? NumeroVendedores { get; init; }

    /// <summary>Identificador de perfil en <c>ZonificacionVenta</c> para el usuario de la fila en el período del informe, si existe fila solapada con <c>IdPerfil</c>.</summary>
    public Guid? IdPerfil { get; init; }
}
