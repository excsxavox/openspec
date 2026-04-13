namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Fila del resumen de incentivos por puntos imputada a un mes calendario y vendedor (o gerente).
/// </summary>
public class IncentivosPuntosResumenMesFilaDto
{
    /// <summary>Año del mes imputado.</summary>
    public int Anio { get; set; }

    /// <summary>Mes (1–12).</summary>
    public int Mes { get; set; }

    /// <summary>Etiqueta para UI (p. ej. ENE - 2026).</summary>
    public string EtiquetaMes { get; set; } = string.Empty;

    /// <summary>Vendedor o identificador de fila en informe gerente.</summary>
    public Guid IdVendedor { get; set; }

    /// <summary>Perfil Nexsa desde zonificación en el mes de la fila.</summary>
    public Guid? IdPerfil { get; set; }

    /// <summary>GUID de lugares con ventas imputadas al mes, separados por coma (ordenados).</summary>
    public string IdLugaresConcatenados { get; set; } = string.Empty;

    /// <summary>
    /// Vigencia en zonificación por lugar (mismo criterio que el detalle listado: fila activa más reciente por usuario-lugar).
    /// Incluye id, nombre, <see cref="IncentivoPuntosLugarVigenciaDto.FechaInicioCambio"/> y <see cref="IncentivoPuntosLugarVigenciaDto.FechaFinCambio"/>; el nombre se completa al enriquecer la respuesta.
    /// </summary>
    public List<IncentivoPuntosLugarVigenciaDto> LugaresConVigenciaZonificacion { get; set; } = new();

    /// <summary>Suma de puntos ganados imputados al mes.</summary>
    public decimal TotalPuntosGanados { get; set; }

    /// <summary>Suma de puntos por digitalización imputados al mes.</summary>
    public decimal TotalPuntosDigitalizados { get; set; }

    /// <summary>
    /// Suma de puntos del catálogo (<c>Tipo=PUNTO</c>, <c>NUMERO_PUNTOS</c> / upgrade) solo para ventas
    /// cobradas en el período con puntos &gt; 0 y digitalizadas en el mismo mes del cobro; es el valor de
    /// <c>parametrosRegla.totalPuntos</c> hacia el motor de reglas (modelo internacional).
    /// </summary>
    public decimal TotalPuntosReglaMotor { get; set; }

    /// <summary>Solo informe gerente: tamaño del equipo.</summary>
    public int NumeroVendedores { get; set; }

    /// <summary>
    /// Comisión por el motor si <see cref="TotalPuntosReglaMotor"/> &gt; 0; si no, 0 sin invocar el motor.
    /// </summary>
    public decimal Comision { get; set; }

    /// <summary>Nombre completo (enriquecimiento vía Usuarios; exportación Reportes).</summary>
    public string? NombreCompleto { get; set; }

    /// <summary>Número de identificación (enriquecimiento vía Usuarios; exportación Reportes).</summary>
    public string? NumeroIdentificacion { get; set; }

    /// <summary>Usuario/correo en Usuarios (enriquecimiento).</summary>
    public string? Usuario { get; set; }

    /// <summary>Nombre del perfil (enriquecimiento vía servicio Perfil).</summary>
    public string? NombrePerfil { get; set; }

    /// <summary>Nombres descriptivos de lugares concatenados (enriquecimiento vía Usuarios).</summary>
    public string? NombresLugaresConcatenados { get; set; }
}
