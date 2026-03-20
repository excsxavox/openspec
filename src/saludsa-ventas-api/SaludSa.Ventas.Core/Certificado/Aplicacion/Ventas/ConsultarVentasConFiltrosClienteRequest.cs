namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para consultar ventas con filtros incluyendo búsqueda por cliente
/// </summary>
public record ConsultarVentasConFiltrosClienteRequest(
    Guid IdCompania,
    string? IdCatEstado = null,
    DateTime? FechaVentaDesde = null,
    DateTime? FechaVentaHasta = null,
    string? NumeroIdentificacion = null,
    string? NombreCliente = null,
    Guid? IdVendedor = null,
    Guid? IdCliente = null,
    int? IdPlan = null,
    IEnumerable<Guid>? IdsJerarquiaZona = null,
    Guid? IdLugar = null,
    IEnumerable<Guid>? IdsLugares = null,
    int? Pagina = null,
    int? TamanoPagina = null,
    /// <summary>Si no es null, filtra ventas por estos IdTenant (hijos en CompaniaNegocios). <see cref="IdCompania"/> sigue usándose para búsqueda de clientes.</summary>
    IReadOnlyList<Guid>? IdsCompaniaVentasJerarquia = null,
    /// <summary>
    /// Si es true, no se cargan nombres/rutas de zonificación por sponsor en el mapeo (p. ej. Administrador de servicios con <c>IgnorarZonificacion</c>).
    /// Reduce llamadas a servicios externos en la lista de ventas.
    /// </summary>
    bool IgnorarEnriquecimientoZonificacion = false);
