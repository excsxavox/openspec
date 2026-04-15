using System.Text.Json.Serialization;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Solicitud para consultar incentivos por agencia: periodo (<see cref="Periodo"/> o <see cref="TipoPeriodo"/>), fechas, sponsor y
/// filtros geográficos opcionales: <see cref="IdLugar"/> (GUIDs) y/o <see cref="Region"/>, <see cref="Zona"/> y/o <see cref="Agencia"/> (combinables).
/// Si todos vienen vacíos, el alcance geográfico es el conjunto de lugares con zonificación activa de la compañía.
/// </summary>
public class ConsultarIncentivosPorAgenciaSolicitudDto
{
    /// <summary>
    /// Contexto de sponsor en la UI: puede ser el <c>IdTenant</c> (GUID de CompaniaNegocio) o, si el front solo envía el código numérico, usar <see cref="IdAffinity"/>.
    /// </summary>
    public string IdTenant { get; set; } = string.Empty;

    /// <summary>
    /// IdAffinity numérico del sponsor (CompaniaNegocio) para APIs que lo exponen; el API lo resuelve vía gRPC Usuarios.
    /// La API <c>incentivos-por-ventas</c> no incluye este campo en el contrato HTTP (usar <see cref="IdTenant"/> y/o <see cref="IdCompania"/>/<see cref="CompaniaId"/>).
    /// </summary>
    public string? IdAffinity { get; set; }

    /// <summary>
    /// Periodo del reporte (p. ej. Trimestral), según catálogo de la aplicación.
    /// </summary>
    public string Periodo { get; set; } = string.Empty;

    /// <summary>
    /// Tipo de periodo enviado por algunas pantallas (p. ej. <c>MENSUAL</c>). Si viene informado, satisface la validación de periodo junto con <see cref="Periodo"/> (JSON: <c>tipoPeriodo</c>).
    /// </summary>
    public string? TipoPeriodo { get; set; }

    /// <summary>
    /// Identificadores de lugar (GUID de agencia/sucursal) alineados con <c>Ventas.ZonificacionVenta.IdLugar</c>.
    /// Si la lista contiene al menos un GUID válido, el filtro usa solo esos lugares (sin región/zona/agencia). JSON: <c>idLugar</c> como cadena única o arreglo.
    /// </summary>
    [JsonConverter(typeof(CadenaOListaCadenasJsonConverter))]
    public List<string>? IdLugar { get; set; }

    /// <summary>
    /// Región(es): nombres o IdAffinity numérico como string (p. ej. <c>["145"]</c>). JSON: cadena o arreglo.
    /// </summary>
    [JsonConverter(typeof(CadenaOListaCadenasJsonConverter))]
    public List<string>? Region { get; set; }

    /// <summary>
    /// Zona(s): nombres o IdAffinity numérico como string. JSON: cadena o arreglo.
    /// </summary>
    [JsonConverter(typeof(CadenaOListaCadenasJsonConverter))]
    public List<string>? Zona { get; set; }

    /// <summary>
    /// Agencia(s): IdLugar GUID, IdAffinity de lugar o <c>Todas</c>. JSON: cadena o arreglo.
    /// Modo <c>ventas</c>: sin valores concretos aquí → resumen por sucursal (<c>tipo</c> <c>Ejecutivo</c>).
    /// Con valores concretos y <c>agencia</c> en <see cref="SeleccionadoTodos"/> → resumen (<c>Ejecutivo</c>).
    /// Con valores concretos y sin <c>agencia</c> en <see cref="SeleccionadoTodos"/> → detalle por vendedor (<c>tipo</c> <c>Agencia</c>).
    /// </summary>
    [JsonConverter(typeof(CadenaOListaCadenasJsonConverter))]
    public List<string>? Agencia { get; set; }

    /// <summary>
    /// Niveles en los que la UI aplicó «seleccionar todos» (p. ej. <c>["agencia"]</c>).
    /// Si incluye <c>agencia</c> junto con valores concretos en <see cref="Agencia"/>, <c>ventas</c> usa resumen por sucursal (<c>Ejecutivo</c>). JSON: <c>seleccionadoTodos</c>.
    /// </summary>
    [JsonConverter(typeof(CadenaOListaCadenasJsonConverter))]
    public List<string>? SeleccionadoTodos { get; set; }

    /// <summary>
    /// Fecha inicial del rango (inclusive), equivalente al inicio del campo Fecha en la UI.
    /// </summary>
    public DateTime? FechaInicio { get; set; }

    /// <summary>
    /// Fecha final del rango (inclusive), equivalente al fin del campo Fecha en la UI.
    /// </summary>
    public DateTime? FechaFin { get; set; }

    /// <summary>
    /// GUID de compañía tal como lo persiste <c>Ventas</c> (<c>Ventas.IdCompania</c>). Si viene informado y es un GUID válido,
    /// el API lo usa directamente en consultas de ventas sin resolver por Usuarios. Opcional; puede alinearse con <see cref="CompaniaId"/>.
    /// </summary>
    public string? IdCompania { get; set; }

    /// <summary>
    /// Mismo significado que <see cref="IdCompania"/> (compatibilidad con otros clientes): GUID persistido en <c>Ventas.IdCompania</c>, sin gRPC.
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

    /// <summary>
    /// Si es <c>true</c>, el número de ejecutivos por mes se toma de la suma de <c>NumeroVendedores</c> en <c>Incentivos.Presupuesto</c>
    /// filtrando por <c>IdCompania</c> y los lugares de la precarga. Uso interno (p. ej. <c>incentivos-por-puntos/consultar-total</c>); no se serializa en JSON.
    /// </summary>
    [JsonIgnore]
    public bool UsarEjecutivosDesdePresupuestoIncentivos { get; set; }

    /// <summary>
    /// Si es <c>true</c>, la salida incluye <see cref="ConsultarIncentivosPorAgenciaConsultaSalidaDto.VentasRealizadasPorEjecutivo"/> (agregado por vendedor y lugar; flujo internacional con CUB).
    /// </summary>
    [JsonIgnore]
    public bool IncluirDesgloseVentasRealizadasPorEjecutivo { get; set; }

    /// <summary>
    /// Si es <c>true</c>, la precarga de incentivos por agencia no consulta CUB ni documentos por certificado; solo resuelve lugares (zonificación + filtros)
    /// y carga métricas de ventas completadas con contrato Affinity por mes. Uso interno: API <c>incentivos-por-ventas</c> (<c>consultar</c> y <c>consultar-total</c>).
    /// La API <c>incentivos-por-puntos</c> no activa esta bandera (precarga con CUB). No se serializa en JSON.
    /// </summary>
    [JsonIgnore]
    public bool ExcluirCubEnPrecargaIncentivosPorAgencia { get; set; }

    /// <summary>
    /// Si tiene valor distinto de <see cref="Guid.Empty"/>, las precargas de ventas (CUB y métricas Affinity sin CUB) y el desglose de ventas realizadas
    /// se restringen a ese <c>Venta.IdVendedor</c>. La API <c>incentivo-mis-ventas</c> solo lo rellena si el cliente envía el GUID en <c>filtrosDinamicos</c>; no se expone como propiedad JSON propia.
    /// </summary>
    [JsonIgnore]
    public Guid? IdUsuarioVendedorConsulta { get; set; }
}
