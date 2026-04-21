namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Respuesta de detalle de incentivos por puntos para una sola persona (vendedor o gerente).
/// </summary>
public class IncentivosPuntosDetallePorPersonaDto
{
    /// <summary>Identificador del vendedor o gerente de la fila.</summary>
    public Guid IdVendedor { get; set; }

    /// <summary>
    /// Detalle por plan o grupo; en informe gerente agregado, solo ventas propias del titular de la fila.
    /// </summary>
    public List<IncentivosPuntosDetallePlanDto> DetallePorPlan { get; set; } = new();

    /// <summary>Ámbito agencias (lugares donde es gerente); misma forma que <see cref="DetallePorPlan"/>.</summary>
    public List<IncentivosPuntosDetallePlanDto> DetallePorAgencia { get; set; } = new();

    /// <summary>Referencias de catálogo.</summary>
    public List<ReferenciasCatalogoPuntosDto> ReferenciasCatalogo { get; set; } = new();

    /// <summary>Total puntos ganados.</summary>
    public decimal TotalPuntosGanados { get; set; }

    /// <summary>Total puntos digitalizados.</summary>
    public decimal TotalPuntosDigitalizados { get; set; }

    /// <summary>Puntos de catálogo elegibles (cobradas y digitalizadas); <c>parametrosRegla.totalPuntos</c> del motor.</summary>
    public decimal TotalPuntosReglaMotor { get; set; }

    /// <summary>Solo gerente: tamaño del equipo.</summary>
    public int NumeroVendedores { get; set; }

    /// <summary>Nombre completo (enriquecimiento).</summary>
    public string? NombreCompleto { get; set; }

    /// <summary>Número de identificación (enriquecimiento).</summary>
    public string? NumeroIdentificacion { get; set; }

    /// <summary>Usuario/correo en Usuarios (enriquecimiento).</summary>
    public string? Usuario { get; set; }

    /// <summary>Nombre del perfil (enriquecimiento).</summary>
    public string? NombrePerfil { get; set; }

    /// <summary>Comisión por motor si hay <see cref="TotalPuntosReglaMotor"/> &gt; 0; si no, 0 sin invocar el motor.</summary>
    public decimal Comision { get; set; }
}
