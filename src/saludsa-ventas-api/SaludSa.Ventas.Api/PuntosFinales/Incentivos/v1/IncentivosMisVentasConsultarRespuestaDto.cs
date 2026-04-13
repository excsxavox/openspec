using System.Text.Json.Serialization;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Respuesta de <c>POST api/ventas/v1/incentivo-mis-ventas/consultar</c>: cabecera de reporte, reglas de comisión y puntos por producto (referencia),
/// resumen de totales del periodo, y tabla pivotada por meses (columnas) y conceptos (filas agrupadas en secciones), alineado a la pantalla «Tabla de Incentivos» del ejecutivo.
/// </summary>
public sealed class IncentivosMisVentasConsultarRespuestaDto
{
    /// <summary>Contexto del reporte (sponsor, ubicación, periodo).</summary>
    [JsonPropertyName("cabecera")]
    public IncentivosMisVentasCabeceraDto Cabecera { get; set; } = new();

    /// <summary>
    /// Tramos de «comisión por cumplimiento de meta» (p. ej. cada N puntos → monto USD). Puede venir vacío hasta integrar lectura explícita de parametrización.
    /// </summary>
    [JsonPropertyName("tramosComisionMetaMensual")]
    public IReadOnlyList<IncentivosMisVentasTramoComisionMetaDto> TramosComisionMetaMensual { get; set; } =
        Array.Empty<IncentivosMisVentasTramoComisionMetaDto>();

    /// <summary>
    /// Referencia de puntos por producto / póliza cobrada para la tarjeta «Valor por producto». Puede venir vacío hasta integrar catálogo de parametrización.
    /// </summary>
    [JsonPropertyName("referenciasPuntosPorProducto")]
    public IReadOnlyList<IncentivosMisVentasProductoPuntosDto> ReferenciasPuntosPorProducto { get; set; } =
        Array.Empty<IncentivosMisVentasProductoPuntosDto>();

    /// <summary>Columnas de meses del periodo (orden cronológico), alineadas al índice de cada celda en <see cref="IncentivosMisVentasLineaMetricaDto.CeldasPorMes"/>.</summary>
    [JsonPropertyName("columnasMes")]
    public IReadOnlyList<IncentivosMisVentasColumnaMesDto> ColumnasMes { get; set; } =
        Array.Empty<IncentivosMisVentasColumnaMesDto>();

    /// <summary>Secciones de la grilla (principal, puntos/pólizas, ventas propias, incentivos, total).</summary>
    [JsonPropertyName("secciones")]
    public IReadOnlyList<IncentivosMisVentasSeccionTablaDto> Secciones { get; set; } =
        Array.Empty<IncentivosMisVentasSeccionTablaDto>();

    /// <summary>
    /// Misma información que <see cref="Secciones"/> en forma plana: cada fila «CONCEPTO DE CÁLCULO» como
    /// clave estable (<see cref="IncentivosMisVentasConceptoCalculoClaveValorDto.Clave"/>) y
    /// <see cref="IncentivosMisVentasConceptoCalculoClaveValorDto.ValoresPorMes"/> (clave de mes <c>yyyy-MM</c> → celda).
    /// Orden: secciones por <see cref="IncentivosMisVentasSeccionTablaDto.Orden"/>, luego líneas en el orden definido en cada sección.
    /// </summary>
    [JsonPropertyName("conceptosCalculo")]
    public IReadOnlyList<IncentivosMisVentasConceptoCalculoClaveValorDto> ConceptosCalculo { get; set; } =
        Array.Empty<IncentivosMisVentasConceptoCalculoClaveValorDto>();

    /// <summary>
    /// Agregado del periodo (fila <c>TOTALES</c>); sustituye al antiguo <c>POST .../consultar-total</c>. <c>null</c> si no hay filas mensuales que permitan calcularlo.
    /// </summary>
    [JsonPropertyName("totalesPeriodo")]
    public IncentivosMisVentasTotalesPeriodoDto? TotalesPeriodo { get; set; }

    /// <summary>Metadatos de paginación cuando la solicitud incluye página y tamaño; <c>null</c> si no aplica.</summary>
    [JsonPropertyName("paginado")]
    public InformacionPaginacion? Paginado { get; set; }
}

/// <summary>
/// Totales del periodo para el ejecutivo (misma fila <c>TOTALES</c> que arma el caso de uso de incentivos por agencia).
/// </summary>
public sealed class IncentivosMisVentasTotalesPeriodoDto
{
    /// <summary>Etiqueta de la fila; normalmente <c>TOTALES</c>.</summary>
    [JsonPropertyName("mes")]
    public string Mes { get; set; } = "TOTALES";

    /// <summary>Suma de ejecutivos según la fila de totales.</summary>
    [JsonPropertyName("numeroEjecutivos")]
    public int NumeroEjecutivos { get; set; }

    /// <summary>Meta del periodo agregada.</summary>
    [JsonPropertyName("metaPeriodo")]
    public decimal MetaPeriodo { get; set; }

    /// <summary>Si la meta está expresada en puntos (afecta cómo interpretar cumplimiento frente a la tabla).</summary>
    [JsonPropertyName("metaPeriodoEsMetaEnPuntos")]
    public bool MetaPeriodoEsMetaEnPuntos { get; set; }

    /// <summary>Total de ventas Affinity del periodo en el universo filtrado.</summary>
    [JsonPropertyName("ventasPeriodo")]
    public decimal VentasPeriodo { get; set; }

    /// <summary>Suma de puntos cobrados en el periodo.</summary>
    [JsonPropertyName("puntosCobradosPeriodo")]
    public decimal PuntosCobradosPeriodo { get; set; }

    /// <summary>Suma de puntos de pólizas digitalizadas cobradas en el periodo.</summary>
    [JsonPropertyName("puntosDigitalizadosPeriodo")]
    public decimal PuntosDigitalizadosPeriodo { get; set; }

    /// <summary>Suma de puntos no digitalizados en el periodo.</summary>
    [JsonPropertyName("puntosNoDigitalizadosPeriodo")]
    public decimal PuntosNoDigitalizadosPeriodo { get; set; }

    /// <summary>Cumplimiento formateado (p. ej. <c>87.78%</c>).</summary>
    [JsonPropertyName("cumplimiento")]
    public string Cumplimiento { get; set; } = string.Empty;

    /// <summary>Mapea la fila de totales del dominio.</summary>
    public static IncentivosMisVentasTotalesPeriodoDto DesdeFila(FilaTablaIncentivosPorAgenciaDto fila)
    {
        ArgumentNullException.ThrowIfNull(fila);
        return new IncentivosMisVentasTotalesPeriodoDto
        {
            Mes = fila.Mes,
            NumeroEjecutivos = fila.NumeroEjecutivos,
            MetaPeriodo = fila.MetaPeriodo,
            MetaPeriodoEsMetaEnPuntos = fila.MetaPeriodoEsMetaEnPuntos,
            VentasPeriodo = fila.VentasPeriodo,
            PuntosCobradosPeriodo = fila.PuntosCobradosPeriodo,
            PuntosDigitalizadosPeriodo = fila.PuntosDigitalizadosPeriodo,
            PuntosNoDigitalizadosPeriodo = fila.PuntosNoDigitalizadosPeriodo,
            Cumplimiento = fila.Cumplimiento ?? string.Empty
        };
    }
}

/// <summary>
/// Metadatos mostrados arriba del reporte.
/// </summary>
public sealed class IncentivosMisVentasCabeceraDto
{
    /// <summary>Nombre comercial del sponsor si el cliente lo envía o se resuelve en evoluciones; puede quedar vacío.</summary>
    [JsonPropertyName("sponsorNombre")]
    public string SponsorNombre { get; set; } = string.Empty;

    /// <summary>Texto de ubicación (p. ej. zona / agencia unificada desde filtros).</summary>
    [JsonPropertyName("ubicacionTexto")]
    public string UbicacionTexto { get; set; } = string.Empty;

    /// <summary>Etiqueta de periodo enviada en la solicitud (p. ej. <c>Trimestral</c>).</summary>
    [JsonPropertyName("periodoTexto")]
    public string PeriodoTexto { get; set; } = string.Empty;

    /// <summary>Tipo de periodo (<c>MENSUAL</c>, etc.) si viene en la solicitud.</summary>
    [JsonPropertyName("tipoPeriodo")]
    public string? TipoPeriodo { get; set; }

    /// <summary>Rango inclusive mostrado en pantalla.</summary>
    [JsonPropertyName("fechaInicio")]
    public DateTime? FechaInicio { get; set; }

    /// <summary>Rango inclusive mostrado en pantalla.</summary>
    [JsonPropertyName("fechaFin")]
    public DateTime? FechaFin { get; set; }

    /// <summary>Ciudad / región derivada de filtros (misma lógica que incentivos-por-ventas).</summary>
    [JsonPropertyName("ciudad")]
    public string Ciudad { get; set; } = string.Empty;

    /// <summary>Departamento / zona o agencia derivada de filtros.</summary>
    [JsonPropertyName("departamento")]
    public string Departamento { get; set; } = string.Empty;
}

/// <summary>
/// Un tramo de comisión asociado a puntos de meta (tarjeta superior).
/// </summary>
public sealed class IncentivosMisVentasTramoComisionMetaDto
{
    /// <summary>Texto para UI (p. ej. «Por cada 15 puntos»).</summary>
    [JsonPropertyName("etiqueta")]
    public string Etiqueta { get; set; } = string.Empty;

    /// <summary>Cantidad de puntos del tramo.</summary>
    [JsonPropertyName("puntosPorTramo")]
    public decimal PuntosPorTramo { get; set; }

    /// <summary>Monto en USD del tramo.</summary>
    [JsonPropertyName("montoUsd")]
    public decimal MontoUsd { get; set; }

    /// <summary>Orden de visualización.</summary>
    [JsonPropertyName("orden")]
    public int Orden { get; set; }
}

/// <summary>
/// Entrada de la tarjeta «Valor por producto (puntos)».
/// </summary>
public sealed class IncentivosMisVentasProductoPuntosDto
{
    /// <summary>Nombre del producto en pantalla.</summary>
    [JsonPropertyName("nombreProducto")]
    public string NombreProducto { get; set; } = string.Empty;

    /// <summary>Puntos por póliza cobrada (o regla equivalente).</summary>
    [JsonPropertyName("puntos")]
    public decimal Puntos { get; set; }

    /// <summary>Código estable para enlazar con filas de cobros cuando exista (opcional).</summary>
    [JsonPropertyName("codigoProducto")]
    public string? CodigoProducto { get; set; }

    /// <summary>Orden de visualización.</summary>
    [JsonPropertyName("orden")]
    public int Orden { get; set; }
}

/// <summary>
/// Una columna de mes en la tabla pivot.
/// </summary>
public sealed class IncentivosMisVentasColumnaMesDto
{
    /// <summary>Clave estable <c>yyyy-MM</c>.</summary>
    [JsonPropertyName("clave")]
    public string Clave { get; set; } = string.Empty;

    /// <summary>Etiqueta corta (p. ej. <c>JULIO</c>).</summary>
    [JsonPropertyName("etiquetaMes")]
    public string EtiquetaMes { get; set; } = string.Empty;

    /// <summary>Etiqueta completa alineada a tabla agencia (p. ej. <c>JUL - 2024</c>).</summary>
    [JsonPropertyName("etiquetaPeriodoTabla")]
    public string EtiquetaPeriodoTabla { get; set; } = string.Empty;

    /// <summary>Año calendario.</summary>
    [JsonPropertyName("anio")]
    public int Anio { get; set; }

    /// <summary>Mes calendario 1–12.</summary>
    [JsonPropertyName("mes")]
    public int Mes { get; set; }
}

/// <summary>
/// Bloque visual de la tabla (encabezado azul en UI).
/// </summary>
public sealed class IncentivosMisVentasSeccionTablaDto
{
    /// <summary>Código estable (p. ej. <c>TABLA_PRINCIPAL</c>).</summary>
    [JsonPropertyName("codigo")]
    public string Codigo { get; set; } = string.Empty;

    /// <summary>Título para la UI.</summary>
    [JsonPropertyName("titulo")]
    public string Titulo { get; set; } = string.Empty;

    /// <summary>Orden de apilamiento vertical.</summary>
    [JsonPropertyName("orden")]
    public int Orden { get; set; }

    /// <summary>Filas de concepto con una celda por mes.</summary>
    [JsonPropertyName("lineas")]
    public IReadOnlyList<IncentivosMisVentasLineaMetricaDto> Lineas { get; set; } =
        Array.Empty<IncentivosMisVentasLineaMetricaDto>();
}

/// <summary>
/// Entrada clave–valor de un concepto de cálculo para consumo directo (mapas por mes sin recorrer <see cref="IncentivosMisVentasSeccionTablaDto"/>).
/// </summary>
public sealed class IncentivosMisVentasConceptoCalculoClaveValorDto
{
    /// <summary>Clave estable (igual que <see cref="IncentivosMisVentasLineaMetricaDto.Codigo"/>).</summary>
    [JsonPropertyName("clave")]
    public string Clave { get; set; } = string.Empty;

    /// <summary>Texto de la columna «CONCEPTO DE CÁLCULO».</summary>
    [JsonPropertyName("conceptoCalculo")]
    public string ConceptoCalculo { get; set; } = string.Empty;

    /// <summary>Código de la sección contenedora (p. ej. <c>TABLA_INCENTIVOS_PRINCIPAL</c>).</summary>
    [JsonPropertyName("codigoSeccion")]
    public string CodigoSeccion { get; set; } = string.Empty;

    /// <summary>
    /// Pista de formato: <c>entero</c>, <c>decimal</c>, <c>moneda</c>, <c>estadoCumple</c>, <c>porcentaje</c>.
    /// </summary>
    [JsonPropertyName("formatoValores")]
    public string FormatoValores { get; set; } = "decimal";

    /// <summary>Resaltar como alerta en UI.</summary>
    [JsonPropertyName("esAlerta")]
    public bool EsAlerta { get; set; }

    /// <summary>Permite navegar a detalle.</summary>
    [JsonPropertyName("permiteDetalle")]
    public bool PermiteDetalle { get; set; }

    /// <summary>Claves <c>yyyy-MM</c> alineadas a <see cref="IncentivosMisVentasConsultarRespuestaDto.ColumnasMes"/>.</summary>
    [JsonPropertyName("valoresPorMes")]
    public IReadOnlyDictionary<string, IncentivosMisVentasCeldaMesDto> ValoresPorMes { get; set; } =
        new Dictionary<string, IncentivosMisVentasCeldaMesDto>();
}

/// <summary>
/// Fila de la grilla: concepto de cálculo + valores por mes.
/// </summary>
public sealed class IncentivosMisVentasLineaMetricaDto
{
    /// <summary>Código estable para i18n, drill-down o reglas (p. ej. <c>META_AGENCIA_PUNTOS</c>).</summary>
    [JsonPropertyName("codigo")]
    public string Codigo { get; set; } = string.Empty;

    /// <summary>Texto de la primera columna («CONCEPTO DE CÁLCULO»).</summary>
    [JsonPropertyName("conceptoCalculo")]
    public string ConceptoCalculo { get; set; } = string.Empty;

    /// <summary>
    /// Pista de formato: <c>entero</c>, <c>decimal</c>, <c>moneda</c>, <c>estadoCumple</c>, <c>porcentaje</c>.
    /// </summary>
    [JsonPropertyName("formatoValores")]
    public string FormatoValores { get; set; } = "decimal";

    /// <summary>Si la UI debe resaltar como alerta (p. ej. pólizas no digitalizadas).</summary>
    [JsonPropertyName("esAlerta")]
    public bool EsAlerta { get; set; }

    /// <summary>Si el valor representa un enlace a detalle (misma semántica que subrayado en mockups).</summary>
    [JsonPropertyName("permiteDetalle")]
    public bool PermiteDetalle { get; set; }

    /// <summary>Una celda por cada elemento de <see cref="IncentivosMisVentasConsultarRespuestaDto.ColumnasMes"/> en el mismo orden.</summary>
    [JsonPropertyName("celdasPorMes")]
    public IReadOnlyList<IncentivosMisVentasCeldaMesDto> CeldasPorMes { get; set; } =
        Array.Empty<IncentivosMisVentasCeldaMesDto>();
}

/// <summary>
/// Valor en una intersección mes × concepto.
/// </summary>
public sealed class IncentivosMisVentasCeldaMesDto
{
    /// <summary>Valor numérico principal (meta, puntos, conteos, moneda si <see cref="IncentivosMisVentasLineaMetricaDto.FormatoValores"/> es <c>moneda</c>).</summary>
    [JsonPropertyName("numero")]
    public decimal? Numero { get; set; }

    /// <summary>Cumplimiento textual cuando <c>formatoValores</c> es <c>porcentaje</c> o texto auxiliar.</summary>
    [JsonPropertyName("texto")]
    public string? Texto { get; set; }

    /// <summary><c>CUMPLE</c> / <c>NO_CUMPLE</c> cuando aplica fila de incentivos estándar.</summary>
    [JsonPropertyName("estadoCumple")]
    public string? EstadoCumple { get; set; }

    /// <summary>
    /// Resumen de paginación para el modal de detalle (p. ej. «Mostrando 1 a 10 de N»); misma forma que <see cref="InformacionPaginacion"/> en otras APIs.
    /// Si la petición incluyó <c>detalleCobrosAgrupacion</c>, refleja la página solicitada del detalle.
    /// </summary>
    [JsonPropertyName("paginado")]
    public InformacionPaginacion? Paginado { get; set; }

    /// <summary>
    /// Filas del modal (identificación, nombre, fecha venta, agencia, producto) cuando el cuerpo de <c>consultar</c> trae <c>detalleCobrosAgrupacion</c> para esta celda; <c>null</c> si no aplica.
    /// </summary>
    [JsonPropertyName("filasDetalleCobrosAgrupacion")]
    public List<IncentivosMisVentasCobrosAgrupacionDetalleFilaDto>? FilasDetalleCobrosAgrupacion { get; set; }
}
