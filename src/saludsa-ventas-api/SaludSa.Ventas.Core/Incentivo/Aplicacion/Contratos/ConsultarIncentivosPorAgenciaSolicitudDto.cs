namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Solicitud para consultar incentivos por agencia, alineada con los filtros de búsqueda de la pantalla (sponsor, periodo, región, zona, agencia y fechas).
/// </summary>
public class ConsultarIncentivosPorAgenciaSolicitudDto
{
    /// <summary>
    /// Contexto de sponsor en la UI: puede ser el <c>IdTenant</c> (GUID de CompaniaNegocio) o, si el front solo envía el código numérico, usar <see cref="IdAffinity"/>.
    /// </summary>
    public string IdTenant { get; set; } = string.Empty;

    /// <summary>
    /// IdAffinity numérico del sponsor (CompaniaNegocio). El API lo resuelve a IdTenant/IdCompania mediante gRPC Usuarios (Companias / CompaniaNegocio).
    /// </summary>
    public string? IdAffinity { get; set; }

    /// <summary>
    /// Periodo del reporte (p. ej. Trimestral), según catálogo de la aplicación.
    /// </summary>
    public string Periodo { get; set; } = string.Empty;

    /// <summary>
    /// Región seleccionada (p. ej. Sierra).
    /// </summary>
    public string Region { get; set; } = string.Empty;

    /// <summary>
    /// Zona seleccionada (p. ej. Centro Sur).
    /// </summary>
    public string Zona { get; set; } = string.Empty;

    /// <summary>
    /// Agencia seleccionada; puede ser un identificador concreto o el valor reservado para “todas” (p. ej. <c>Todas</c>), según acuerdo con el front.
    /// </summary>
    public string Agencia { get; set; } = string.Empty;

    /// <summary>
    /// Fecha inicial del rango (inclusive), equivalente al inicio del campo Fecha en la UI.
    /// </summary>
    public DateTime? FechaInicio { get; set; }

    /// <summary>
    /// Fecha final del rango (inclusive), equivalente al fin del campo Fecha en la UI.
    /// </summary>
    public DateTime? FechaFin { get; set; }

    /// <summary>
    /// Identificador de la compañía (GUID como string). Opcional; puede alinearse con <see cref="CompaniaId"/>.
    /// </summary>
    public string? IdCompania { get; set; }

    /// <summary>
    /// Identificador de la compañía (compatibilidad con otros clientes).
    /// </summary>
    public string CompaniaId { get; set; } = string.Empty;

    /// <summary>
    /// Página solicitada (base 1). Debe enviarse junto con <see cref="TamanoPagina"/>.
    /// </summary>
    public int? Pagina { get; set; }

    /// <summary>
    /// Tamaño de página. Debe enviarse junto con <see cref="Pagina"/>.
    /// </summary>
    public int? TamanoPagina { get; set; }
}
