using System.Text.Json.Serialization;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Solicitud común para las consultas de incentivos por puntos (resumen mensual, detalle listado y detalle por persona).
/// </summary>
public class ConsultarIncentivosPuntosSolicitudDto
{
    /// <summary>Identificador de compañía (GUID como string).</summary>
    public string CompaniaId { get; set; } = string.Empty;

    /// <summary>Alias opcional de compañía; el controlador puede sincronizarlo con <see cref="CompaniaId"/>.</summary>
    public string? IdCompania { get; set; }

    /// <summary>Inicio del período (inclusive).</summary>
    public DateTime? FechaInicio { get; set; }

    /// <summary>Fin del período (inclusive).</summary>
    public DateTime? FechaFin { get; set; }

    /// <summary>Código de perfil del informe (ej. COMISIONA, GERENTE).</summary>
    public string? CodigoPerfil { get; set; }

    /// <summary>Identificadores de lugar (zonificación).</summary>
    public List<string>? IdLugar { get; set; }

    /// <summary>Identificadores de vendedor (GUID como string).</summary>
    public List<string>? Vendedores { get; set; }

    /// <summary>Identificadores de gerente (GUID como string).</summary>
    public List<string>? Gerentes { get; set; }

    /// <summary>Código de parametrización del incentivo en BDD (ej. filas <c>IncentivoParametros</c>).</summary>
    public string? CodigoIncentivoParametros { get; set; }

    /// <summary>Página (base 1) si hay paginación.</summary>
    public int? Pagina { get; set; }

    /// <summary>Tamaño de página.</summary>
    public int? TamanoPagina { get; set; }

    /// <summary>
    /// Si es <see langword="true"/> y hay <see cref="Pagina"/> y <see cref="TamanoPagina"/>, el resumen por mes pagina por
    /// <c>IdVendedor</c> distinto: <c>TotalRegistros</c> es el número de vendedores y <c>Datos</c> incluye todas las filas
    /// (por mes) de los vendedores de esa página. El endpoint HTTP <c>resumen-por-mes/consultar</c> lo activa al paginar.
    /// </summary>
    public bool PaginarResumenPorVendedor { get; set; }

    /// <summary>
    /// Si es <see langword="true"/>, el detalle listado se agrupa por <c>IdVendedor</c> tras unir tramos mensuales
    /// (suma de totales, concatenación de textos y unión de listas según reglas de negocio). El endpoint HTTP
    /// <c>detalle/consultar</c> lo activa.
    /// </summary>
    public bool AgruparDetalleListadoPorVendedor { get; set; }

    /// <summary>
    /// Colección de perfiles Nexsa y código de rol base (contrato incentivos); obligatoria en las consultas alineadas con exportación v2.
    /// </summary>
    [JsonPropertyName("perfiles")]
    public List<PerfilIncentivoExportacionEntrada>? Perfiles { get; set; }
}
