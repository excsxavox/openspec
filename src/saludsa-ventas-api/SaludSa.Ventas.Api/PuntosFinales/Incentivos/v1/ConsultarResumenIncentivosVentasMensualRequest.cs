using System.Text.Json.Serialization;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Cuerpo HTTP para consultar el resumen mensual de incentivos por ventas.
/// </summary>
public class ConsultarResumenIncentivosVentasMensualRequest
{
    /// <summary>
    /// Obtiene o establece el identificador de compañía (tenant) como GUID en texto.
    /// </summary>
    public string IdCompania { get; set; } = string.Empty;

    /// <summary>
    /// Obtiene o establece el primer día del mes (parte fecha).
    /// </summary>
    [JsonRequired]
    public DateTime FechaInicio { get; set; }

    /// <summary>
    /// Obtiene o establece el último día del mes inclusive (parte fecha).
    /// </summary>
    [JsonRequired]
    public DateTime FechaFin { get; set; }

    /// <summary>
    /// Obtiene o establece el filtro opcional de vendedores.
    /// </summary>
    public List<Guid>? Vendedores { get; set; }

    /// <summary>
    /// Obtiene o establece el filtro opcional de gerentes.
    /// </summary>
    public List<Guid>? Gerentes { get; set; }

    /// <summary>
    /// Obtiene o establece los lugares raíz (el caso de uso los expande con hijos).
    /// </summary>
    public List<Guid>? Lugar { get; set; }

    /// <summary>
    /// Obtiene o establece el código de perfil del informe (obligatorio).
    /// </summary>
    public string CodigoPerfil { get; set; } = string.Empty;

    /// <summary>
    /// Obtiene o establece la página (1-based) si hay paginación.
    /// </summary>
    public int? Pagina { get; set; }

    /// <summary>
    /// Obtiene o establece el tamaño de página si hay paginación.
    /// </summary>
    public int? TamanoPagina { get; set; }

    /// <summary>
    /// Obtiene o establece el código de incentivo para leer parámetros de planes; opcional.
    /// </summary>
    public string? CodigoIncentivoParametros { get; set; }

    /// <summary>
    /// Obtiene o establece los perfiles Nexsa y códigos de rol (contrato incentivos).
    /// </summary>
    [JsonPropertyName("perfiles")]
    public List<PerfilIncentivoExportacionEntrada>? Perfiles { get; set; }
}
