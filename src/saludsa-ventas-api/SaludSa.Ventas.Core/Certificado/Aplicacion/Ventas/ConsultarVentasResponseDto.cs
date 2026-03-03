using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Respuesta del endpoint de consulta de ventas.
/// Incluye datos paginados y el contexto de zona del usuario para indicar el alcance de las ventas devueltas.
/// </summary>
public class ConsultarVentasResponseDto
{
    /// <summary>
    /// Lista de ventas de la página actual.
    /// </summary>
    public List<VentaConClienteDto> Datos { get; set; } = new();

    /// <summary>
    /// Información de paginación (total, página actual, tamaño de página, total de páginas).
    /// </summary>
    public InformacionPaginacion Paginado { get; set; } = new();

    /// <summary>
    /// Contexto de zona del usuario: indica si las ventas son solo de su zona o también de zonas dependientes.
    /// </summary>
    public ContextoZonaVentasDto ContextoZona { get; set; } = new ContextoZonaVentasDto(
        EsSoloMiZona: true,
        EsUltimoNivel: true,
        Descripcion: "Solo sus ventas",
        IdZona: Guid.Empty,
        IdsZonasVisibles: Array.Empty<Guid>(),
        IdsLugaresVisibles: null);

    /// <summary>
    /// Contexto de lugar cuando se aplicó filtro por lugar: indica si las ventas son solo de ese lugar o también de sus sucursales hijas. Null si no se filtró por lugar.
    /// </summary>
    public ContextoLugarVentasDto? ContextoLugar { get; set; }
}
