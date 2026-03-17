namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Request para consultar el reporte de incentivos (resumen orquestado).
/// Todos los parámetros van al primer nivel.
/// </summary>
public class ConsultarReporteIncentivosRequest
{
    /// <summary>
    /// Identificador de la compañía (GUID como string).
    /// </summary>
    public string CompaniaId { get; set; } = string.Empty;

    /// <summary>
    /// Código del incentivo (ej. ResumenIncentivosInternacional).
    /// </summary>
    public string CodigoIncentivo { get; set; } = string.Empty;

    /// <summary>
    /// Inicio del período (inclusive).
    /// </summary>
    public DateTime? FechaInicio { get; set; }

    /// <summary>
    /// Fin del período (inclusive).
    /// </summary>
    public DateTime? FechaFin { get; set; }

    /// <summary>
    /// Identificador de la compañía en el contexto (GUID como string). Puede coincidir con CompaniaId.
    /// </summary>
    public string? IdCompania { get; set; }

    /// <summary>
    /// Lista de IDs de lugar (zonificación). Los lugares ya vienen resueltos según el perfil del usuario.
    /// </summary>
    public IReadOnlyList<string>? IdLugar { get; set; }

    /// <summary>
    /// Código del perfil del usuario que consulta (ej. Vendedor, Gerente). Se envía a la Function para parametrización por perfil.
    /// </summary>
    public string? CodigoPerfil { get; set; }

    /// <summary>
    /// Lista de IDs de vendedor/asesor.
    /// </summary>
    public IReadOnlyList<string>? Vendedores { get; set; }

    /// <summary>
    /// Lista de IDs de gerentes. Se envían en el contexto como idGerentes; si no está vacía, el backend construye gerentesVendedores para las Functions.
    /// </summary>
    public IReadOnlyList<string>? Gerentes { get; set; }

    /// <summary>
    /// Página solicitada (base 1).
    /// </summary>
    public int? Pagina { get; set; }

    /// <summary>
    /// Tamaño de página.
    /// </summary>
    public int? TamanoPagina { get; set; }
}
