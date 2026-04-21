using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Contexto normalizado para el puerto de agregación (ventas + zonificación en infraestructura).
/// </summary>
public class ConsultarResumenIncentivosVentasMensualContextoAgregacionDto
{
    /// <summary>Compañía del informe.</summary>
    public Guid IdCompania { get; set; }

    /// <summary>Inicio del mes (inclusive).</summary>
    public DateTime FechaInicioReporte { get; set; }

    /// <summary>Fin exclusivo del mes (primer instante después del último día).</summary>
    public DateTime FechaFinReporteExclusiva { get; set; }

    /// <summary>Perfil del informe.</summary>
    public string CodigoPerfil { get; set; } = string.Empty;

    /// <summary>Vendedores explícitos o null.</summary>
    public IReadOnlyList<Guid>? IdsVendedores { get; set; }

    /// <summary>Gerentes explícitos o null.</summary>
    public IReadOnlyList<Guid>? IdsGerentes { get; set; }

    /// <summary>Lugares expandidos (incluye hijos) o null sin filtro por lugar.</summary>
    public IReadOnlyList<Guid>? IdsLugaresExpandidos { get; set; }

    /// <summary>Id numérico de plan titular solo.</summary>
    public int IdPlanTitularSolo { get; set; }

    /// <summary>Id numérico de plan titular + familia.</summary>
    public int IdPlanTitularFamilia { get; set; }

    /// <summary>Perfiles Nexsa del contrato de la solicitud.</summary>
    public IReadOnlyList<PerfilIncentivoExportacionEntrada>? Perfiles { get; set; }

    /// <summary>
    /// Ids de perfil permitidos para filas de <c>ZonificacionVenta</c> en esta pasada; null sin filtro por id de perfil.
    /// </summary>
    public IReadOnlySet<Guid>? IdsPerfilZonificacionPermitidos { get; set; }
}
