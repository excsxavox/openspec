using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Response con listado de clientes
/// </summary>
public record ConsultarClientesListadoResponse
{
    /// <summary>
    /// Lista de clientes
    /// </summary>
    public List<ClienteListadoDto> Clientes { get; init; } = new();

    /// <summary>
    /// Total de registros (para paginación)
    /// </summary>
    public int TotalRegistros { get; init; }

    /// <summary>
    /// Página actual (si aplica paginación)
    /// </summary>
    public int? Pagina { get; init; }

    /// <summary>
    /// Tamaño de página (si aplica paginación)
    /// </summary>
    public int? TamanoPagina { get; init; }
}
