namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Contexto del request de consulta del reporte de incentivos.
/// Incluye fechas, filtros de lugar/vendedores y paginación.
/// </summary>
public class ContextoReporteIncentivosDto
{
    /// <summary>Inicio del período (inclusive).</summary>
    public DateTime? FechaInicio { get; set; }

    /// <summary>Fin del período (inclusive).</summary>
    public DateTime? FechaFin { get; set; }

    /// <summary>Identificador de la compañía (GUID como string).</summary>
    public string? IdCompania { get; set; }

    /// <summary>Lista de IDs de lugar (zonificación).</summary>
    public IReadOnlyList<string>? IdLugar { get; set; }

    /// <summary>Código del perfil del usuario que consulta (ej. Vendedor, Gerente). Se envía a la Function.</summary>
    public string? CodigoPerfil { get; set; }

    /// <summary>Lista de IDs de vendedor/asesor.</summary>
    public IReadOnlyList<string>? Vendedores { get; set; }

    /// <summary>Lista de IDs de gerentes. Se envían en el contexto como idGerentes; si no está vacía, se construye gerentesVendedores para las Functions.</summary>
    public IReadOnlyList<string>? Gerentes { get; set; }

    /// <summary>Página solicitada (base 1).</summary>
    public int? Pagina { get; set; }

    /// <summary>Tamaño de página.</summary>
    public int? TamanoPagina { get; set; }
}
