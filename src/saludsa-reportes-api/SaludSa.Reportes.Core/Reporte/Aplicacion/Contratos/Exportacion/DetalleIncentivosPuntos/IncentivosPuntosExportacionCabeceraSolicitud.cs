namespace Reportes.Aplicacion.Contratos;

/// <summary>
/// Parámetros de cabecera y contexto para exportación Excel de incentivos por puntos (equivalente a los filtros de consulta en Ventas).
/// </summary>
public sealed class IncentivosPuntosExportacionCabeceraSolicitud
{
    /// <summary>Identificador de compañía (GUID como texto).</summary>
    public string CompaniaId { get; set; } = string.Empty;

    /// <summary>Código de incentivo / informe (resumen, listado, detalle).</summary>
    public string CodigoIncentivo { get; set; } = string.Empty;

    /// <summary>Fecha inicio en ISO 8601, si aplica.</summary>
    public string FechaInicioIso { get; set; } = string.Empty;

    /// <summary>Fecha fin en ISO 8601, si aplica.</summary>
    public string FechaFinIso { get; set; } = string.Empty;

    /// <summary>Identificador de tenant, si aplica.</summary>
    public string IdTenant { get; set; } = string.Empty;

    /// <summary>Identificadores de lugar.</summary>
    public List<string> IdLugar { get; } = new();

    /// <summary>Código de perfil, si aplica.</summary>
    public string CodigoPerfil { get; set; } = string.Empty;

    /// <summary>Identificadores de vendedores.</summary>
    public List<string> Vendedores { get; } = new();

    /// <summary>Identificadores de gerentes.</summary>
    public List<string> Gerentes { get; } = new();
}
