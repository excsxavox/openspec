namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Fila del detalle listado de incentivos por puntos (período, múltiples personas).
/// </summary>
public class IncentivosPuntosDetalleListadoFilaDto
{
    /// <summary>Identificador de la persona de la fila.</summary>
    public Guid IdVendedor { get; set; }

    /// <summary>Perfil Nexsa desde zonificación en el período.</summary>
    public Guid? IdPerfil { get; set; }

    /// <summary>
    /// Tras agrupar detalle por <see cref="IdVendedor"/> en multimes, GUIDs de perfil distintos separados por coma
    /// (orden de primera aparición). Si solo hay un perfil, coincide con <see cref="IdPerfil"/> y puede omitirse en cliente.
    /// </summary>
    public string? IdsPerfilConcatenados { get; set; }

    /// <summary>Cadena de GUID de lugares separados por coma.</summary>
    public string IdLugaresConcatenados { get; set; } = string.Empty;

    /// <summary>Vigencia por lugar alineada con <see cref="IdLugaresConcatenados"/>.</summary>
    public List<IncentivoPuntosLugarVigenciaDto> LugaresConVigenciaZonificacion { get; set; } = new();

    /// <summary>
    /// Detalle por plan o grupo de producto. En informe gerente con agregación (equipo bajo gerente),
    /// solo incluye ventas donde el autor de la venta es la persona de la fila (gerente).
    /// </summary>
    public List<IncentivosPuntosDetallePlanDto> DetallePorPlan { get; set; } = new();

    /// <summary>
    /// Desglose por agrupación de catálogo (misma forma que <see cref="DetallePorPlan"/>), fusionando ventas en lugares
    /// donde la persona es gerente en el período; solo informe gerente sin flujo vendedor en la raíz del código de perfil.
    /// </summary>
    public List<IncentivosPuntosDetallePlanDto> DetallePorAgencia { get; set; } = new();

    /// <summary>Referencias de catálogo para la fila.</summary>
    public List<ReferenciasCatalogoPuntosDto> ReferenciasCatalogo { get; set; } = new();

    /// <summary>Total puntos ganados en el período.</summary>
    public decimal TotalPuntosGanados { get; set; }

    /// <summary>Total puntos digitalizados en el período.</summary>
    public decimal TotalPuntosDigitalizados { get; set; }

    /// <summary>
    /// Puntos de catálogo <c>Tipo=PUNTO</c> solo en ventas cobradas (puntos &gt; 0) y digitalizadas en el período;
    /// equivale a <c>parametrosRegla.totalPuntos</c> del motor.
    /// </summary>
    public decimal TotalPuntosReglaMotor { get; set; }

    /// <summary>Solo gerente: vendedores del equipo.</summary>
    public int NumeroVendedores { get; set; }

    /// <summary>Nombre completo (enriquecimiento).</summary>
    public string? NombreCompleto { get; set; }

    /// <summary>Número de identificación (enriquecimiento).</summary>
    public string? NumeroIdentificacion { get; set; }

    /// <summary>Usuario/correo en Usuarios (enriquecimiento); en exportaciones se usa como código de agente.</summary>
    public string? Usuario { get; set; }

    /// <summary>Nombre del perfil (enriquecimiento).</summary>
    public string? NombrePerfil { get; set; }

    /// <summary>Nombres de lugares concatenados (enriquecimiento).</summary>
    public string? NombresLugaresConcatenados { get; set; }

    /// <summary>Comisión por motor si <see cref="TotalPuntosReglaMotor"/> &gt; 0; si no, 0 sin invocar el motor.</summary>
    public decimal Comision { get; set; }
}
