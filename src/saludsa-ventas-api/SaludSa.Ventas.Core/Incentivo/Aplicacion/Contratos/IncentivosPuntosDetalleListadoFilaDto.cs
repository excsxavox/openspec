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

    /// <summary>Cadena de GUID de lugares separados por coma.</summary>
    public string IdLugaresConcatenados { get; set; } = string.Empty;

    /// <summary>Vigencia por lugar alineada con <see cref="IdLugaresConcatenados"/>.</summary>
    public List<IncentivoPuntosLugarVigenciaDto> LugaresConVigenciaZonificacion { get; set; } = new();

    /// <summary>Detalle por plan o grupo de producto.</summary>
    public List<IncentivosPuntosDetallePlanDto> DetallePorPlan { get; set; } = new();

    /// <summary>Referencias de catálogo para la fila.</summary>
    public List<ReferenciasCatalogoPuntosDto> ReferenciasCatalogo { get; set; } = new();

    /// <summary>Total puntos ganados en el período.</summary>
    public decimal TotalPuntosGanados { get; set; }

    /// <summary>Total puntos digitalizados en el período.</summary>
    public decimal TotalPuntosDigitalizados { get; set; }

    /// <summary>Solo gerente: vendedores del equipo.</summary>
    public int NumeroVendedores { get; set; }

    /// <summary>Nombre completo (enriquecimiento).</summary>
    public string? NombreCompleto { get; set; }

    /// <summary>Número de identificación (enriquecimiento).</summary>
    public string? NumeroIdentificacion { get; set; }

    /// <summary>Nombre del perfil (enriquecimiento).</summary>
    public string? NombrePerfil { get; set; }

    /// <summary>Nombres de lugares concatenados (enriquecimiento).</summary>
    public string? NombresLugaresConcatenados { get; set; }

    /// <summary>Comisión del período vía motor de reglas (META + total puntos); 0 si no aplica.</summary>
    public decimal Comision { get; set; }
}
