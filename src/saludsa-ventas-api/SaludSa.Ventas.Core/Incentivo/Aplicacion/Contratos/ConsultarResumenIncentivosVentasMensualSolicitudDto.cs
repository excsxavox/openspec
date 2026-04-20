using System.Text.Json.Serialization;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Entrada del caso de uso reutilizable: resumen mensual de incentivos en modelo por ventas.
/// </summary>
public class ConsultarResumenIncentivosVentasMensualSolicitudDto
{
    /// <summary>Identificador de compañía (tenant) como GUID en texto.</summary>
    public string IdCompania { get; set; } = string.Empty;

    /// <summary>Primer día del mes (parte fecha).</summary>
    public DateTime FechaInicio { get; set; }

    /// <summary>Último día del mes inclusive (parte fecha).</summary>
    public DateTime FechaFin { get; set; }

    /// <summary>Filtro opcional de vendedores.</summary>
    public IReadOnlyList<Guid>? Vendedores { get; set; }

    /// <summary>Filtro opcional de gerentes (informe con perfil gerente).</summary>
    public IReadOnlyList<Guid>? Gerentes { get; set; }

    /// <summary>Lugares raíz; el caso de uso los expande con hijos vía Usuarios.</summary>
    public IReadOnlyList<Guid>? Lugar { get; set; }

    /// <summary>Código de perfil del informe; obligatorio.</summary>
    public string CodigoPerfil { get; set; } = string.Empty;

    /// <summary>Página (1-based) si hay paginación.</summary>
    public int? Pagina { get; set; }

    /// <summary>Tamaño de página si hay paginación.</summary>
    public int? TamanoPagina { get; set; }

    /// <summary>Código de incentivo para leer parámetros de planes; si es null se usa el valor por defecto del dominio.</summary>
    public string? CodigoIncentivoParametros { get; set; }

    /// <summary>Perfiles Nexsa y códigos de rol (contrato incentivos).</summary>
    [JsonPropertyName("perfiles")]
    public List<PerfilIncentivoExportacionEntrada>? Perfiles { get; set; }
}
