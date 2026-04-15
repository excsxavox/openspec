using System.Text.Json;
using System.Text.Json.Serialization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Cuerpo JSON de <c>api/ventas/v1/incentivos-por-ventas</c> y de <c>api/ventas/v1/incentivo-mis-ventas</c>: mismos filtros que la consulta por agencia excepto
/// <c>idAffinity</c> del sponsor (no forma parte del contrato; la resolución usa <c>idTenant</c> y/o <c>idCompania</c>/<c>companiaId</c>).
/// En <c>incentivo-mis-ventas</c>, el filtro por <c>Ventas.IdVendedor</c> es opcional: solo aplica si se envía el GUID en <c>filtrosDinamicos</c> (p. ej. <c>idUsuarioVendedor</c>).
/// </summary>
public sealed class ConsultarIncentivosPorVentasRequest
{
    /// <summary>GUID de compañía negocio (tenant) cuando no se envía <c>idCompania</c> de <c>Ventas</c>.</summary>
    public string IdTenant { get; set; } = string.Empty;

    /// <summary>Periodo del reporte (p. ej. trimestral).</summary>
    public string Periodo { get; set; } = string.Empty;

    /// <summary>Tipo de periodo (p. ej. <c>MENSUAL</c>); JSON: <c>tipoPeriodo</c>.</summary>
    public string? TipoPeriodo { get; set; }

    /// <summary>Identificadores de lugar (GUID). JSON: cadena o arreglo.</summary>
    [JsonConverter(typeof(CadenaOListaCadenasJsonConverter))]
    public List<string>? IdLugar { get; set; }

    /// <summary>Región(es); JSON: cadena o arreglo.</summary>
    [JsonConverter(typeof(CadenaOListaCadenasJsonConverter))]
    public List<string>? Region { get; set; }

    /// <summary>Zona(s); JSON: cadena o arreglo.</summary>
    [JsonConverter(typeof(CadenaOListaCadenasJsonConverter))]
    public List<string>? Zona { get; set; }

    /// <summary>Agencia(s); JSON: cadena o arreglo.</summary>
    [JsonConverter(typeof(CadenaOListaCadenasJsonConverter))]
    public List<string>? Agencia { get; set; }

    /// <summary>Niveles con «seleccionar todos»; JSON: <c>seleccionadoTodos</c>.</summary>
    [JsonConverter(typeof(CadenaOListaCadenasJsonConverter))]
    public List<string>? SeleccionadoTodos { get; set; }

    /// <summary>Fecha inicial del rango (inclusive).</summary>
    public DateTime? FechaInicio { get; set; }

    /// <summary>Fecha final del rango (inclusive).</summary>
    public DateTime? FechaFin { get; set; }

    /// <summary>GUID persistido en <c>Ventas.IdCompania</c>.</summary>
    public string? IdCompania { get; set; }

    /// <summary>Mismo significado que <see cref="IdCompania"/> (compatibilidad).</summary>
    public string CompaniaId { get; set; } = string.Empty;

    /// <summary>Página (base 1), con <see cref="TamanoPagina"/>.</summary>
    public int? Pagina { get; set; }

    /// <summary>Tamaño de página.</summary>
    public int? TamanoPagina { get; set; }

    /// <summary>
    /// Filtros dinámicos del motor de reportes (mismas claves que agencia: región, zona, lugar, etc.).
    /// En <c>incentivo-mis-ventas</c>, si se envía un GUID de vendedor en alguna de
    /// <c>idVendedor</c>, <c>id_vendedor</c>, <c>idUsuarioVendedor</c>, <c>id_usuario_vendedor</c>,
    /// <c>idVendedorConsulta</c> o <c>id_vendedor_consulta</c>, restringe precarga y desglose a ese <c>Ventas.IdVendedor</c>; si no se envía, no se filtra por vendedor.
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }

    /// <summary>
    /// Solo <c>incentivo-mis-ventas/consultar</c>. Opcional: si se envían <c>codigoLinea</c> y <c>claveMes</c>,
    /// la misma respuesta incluye <c>filasDetalleCobrosAgrupacion</c> y <c>paginado</c> actualizados en esa celda.
    /// </summary>
    public IncentivosMisVentasDetalleCobrosAgrupacionEnConsultaDto? DetalleCobrosAgrupacion { get; set; }

    /// <summary>
    /// Construye la solicitud interna para <see cref="SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos.IConsultarIncentivosPorAgenciaCasoDeUso"/> sin <c>IdAffinity</c>.
    /// </summary>
    public ConsultarIncentivosPorAgenciaRequest ToAgenciaRequest()
    {
        return new ConsultarIncentivosPorAgenciaRequest
        {
            IdTenant = IdTenant,
            Periodo = Periodo,
            TipoPeriodo = TipoPeriodo,
            IdLugar = IdLugar?.ToList(),
            Region = Region?.ToList(),
            Zona = Zona?.ToList(),
            Agencia = Agencia?.ToList(),
            SeleccionadoTodos = SeleccionadoTodos?.ToList(),
            FechaInicio = FechaInicio,
            FechaFin = FechaFin,
            IdCompania = IdCompania,
            CompaniaId = CompaniaId,
            Pagina = Pagina,
            TamanoPagina = TamanoPagina,
            FiltrosDinamicos = FiltrosDinamicos == null
                ? null
                : new Dictionary<string, JsonElement>(FiltrosDinamicos)
        };
    }
}
