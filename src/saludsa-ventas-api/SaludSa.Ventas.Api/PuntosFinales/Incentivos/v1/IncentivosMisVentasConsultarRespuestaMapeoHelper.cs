using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Arma <see cref="IncentivosMisVentasConsultarRespuestaDto"/> a partir de la salida del caso de uso de incentivos por agencia
/// (tabla mensual ya filtrada al vendedor del token).
/// </summary>
public static class IncentivosMisVentasConsultarRespuestaMapeoHelper
{
    /// <summary>
    /// Tarjetas superiores y líneas de cobros por agrupación que enriquecen la respuesta de <c>consultar</c>.
    /// </summary>
    /// <param name="TramosComisionMetaMensual">Tramos «comisión por cumplimiento de meta»; <c>null</c> se trata como vacío.</param>
    /// <param name="ReferenciasPuntosPorProducto">Referencia «valor por producto (puntos)»; <c>null</c> se trata como vacío.</param>
    /// <param name="LineasCobrosAgrupacionMesActual">Líneas cobros mes actual por agrupación.</param>
    /// <param name="LineasCobrosAgrupacionMesesAnteriores">Líneas cobros meses anteriores por agrupación.</param>
    public readonly record struct ParametrosEnriquecimientoConsultarRespuesta(
        IReadOnlyList<IncentivosMisVentasTramoComisionMetaDto>? TramosComisionMetaMensual = null,
        IReadOnlyList<IncentivosMisVentasProductoPuntosDto>? ReferenciasPuntosPorProducto = null,
        IReadOnlyList<IncentivosMisVentasLineaMetricaDto>? LineasCobrosAgrupacionMesActual = null,
        IReadOnlyList<IncentivosMisVentasLineaMetricaDto>? LineasCobrosAgrupacionMesesAnteriores = null);

    private const string CODIGO_SECCION_TABLA_PRINCIPAL = "TABLA_INCENTIVOS_PRINCIPAL";
    private const string CODIGO_SECCION_PUNTOS_POLIZAS = "PUNTOS_Y_POLIZAS";
    private const string CODIGO_SECCION_VENTAS_PROPIAS = "VENTAS_PROPIAS_PUNTOS";
    private const string CODIGO_SECCION_INCENTIVOS_ESTANDAR = "INCENTIVOS_ESTANDAR";
    private const string CODIGO_SECCION_TOTAL_RECIBIR = "TOTAL_A_RECIBIR";

    private const string CODIGO_META_AGENCIA_PUNTOS = "META_AGENCIA_PUNTOS";
    private const string CODIGO_TOTAL_PUNTOS_AGENCIA = "TOTAL_PUNTOS_AGENCIA";
    private const string CODIGO_TOTAL_PUNTOS_DIGITALIZADAS = "TOTAL_PUNTOS_POLIZAS_DIGITALIZADAS";
    private const string CODIGO_POLIZAS_NO_COBRADAS_PUNTOS = "POLIZAS_NO_COBRADAS_PUNTOS_EJECUTIVO";
    private const string CODIGO_PUNTOS_NO_DIGITALIZADOS = "PUNTOS_NO_DIGITALIZADOS_PERIODO";

    private const string CODIGO_EP_PROPIAS_ACTUAL = "COBROS_EP_VENTAS_PROPIAS_MES_ACTUAL";
    private const string CODIGO_EP_PROPIAS_ANTERIORES = "COBROS_EP_VENTAS_PROPIAS_MESES_ANTERIORES";
    private const string CODIGO_HP_PROPIAS_ACTUAL = "COBROS_HP_VENTAS_PROPIAS_MES_ACTUAL";
    private const string CODIGO_HP_PROPIAS_ANTERIORES = "COBROS_HP_VENTAS_PROPIAS_MESES_ANTERIORES";

    private const string CODIGO_INCENTIVOS_ESTANDAR = "INCENTIVOS_ESTANDAR";
    private const string CODIGO_TOTAL_RECIBIR = "TOTAL_A_RECIBIR";

    /// <summary>Líneas de la tabla principal que no deben exponerse en <c>incentivo-mis-ventas/consultar</c> (código estable).</summary>
    private const string CodigoLineaExcluidaVentasAffinityMes = "VENTAS_COMPLETADAS_AFINITY_MES";

    private const string CodigoLineaExcluidaPuntosCobradosPeriodo = "PUNTOS_COBRADOS_PERIODO";
    private const string CodigoLineaExcluidaNumeroEjecutivos = "NUMERO_EJECUTIVOS";
    private const string CodigoLineaExcluidaCumplimiento = "CUMPLIMIENTO";

    /// <summary>Misma semántica que <see cref="CodigoLineaExcluidaVentasAffinityMes"/> por si una versión antigua no envía <c>codigo</c> coherente.</summary>
    private const string ConceptoUiVentasAffinity = "Ventas completadas con contrato Affinity";

    private const string ConceptoUiPuntosCobrados = "Puntos cobrados";
    private const string ConceptoUiNumeroEjecutivos = "Número de ejecutivos";
    private const string ConceptoUiCumplimiento = "Cumplimiento";

    private static readonly HashSet<string> CodigosLineaExcluidasMisVentas =
        new(StringComparer.Ordinal)
        {
            CodigoLineaExcluidaVentasAffinityMes,
            CodigoLineaExcluidaPuntosCobradosPeriodo,
            CodigoLineaExcluidaNumeroEjecutivos,
            CodigoLineaExcluidaCumplimiento
        };

    private const string FORMATO_VALORES_ENTERO = "entero";
    private const string FORMATO_VALORES_DECIMAL = "decimal";
    private const string FORMATO_VALORES_MONEDA = "moneda";
    private const string FORMATO_VALORES_ESTADO_CUMPLE = "estadoCumple";

    private static readonly CultureInfo CulturaEtiquetaMes = CultureInfo.GetCultureInfo("es-ES");

    /// <summary>
    /// Retira de cada sección las filas que no deben enviarse en <c>incentivo-mis-ventas/consultar</c>.
    /// </summary>
    private static void QuitarLineasNoExponerEnMisVentas(List<IncentivosMisVentasSeccionTablaDto> secciones)
    {
        for (var i = 0; i < secciones.Count; i++)
        {
            var s = secciones[i];
            var lineasOriginales = s.Lineas;
            if (lineasOriginales == null || lineasOriginales.Count == 0)
            {
                continue;
            }

            var lineasFiltradas = lineasOriginales.Where(l => !EsLineaMetricaExcluidaMisVentas(l)).ToList();
            if (lineasFiltradas.Count == lineasOriginales.Count)
            {
                continue;
            }

            secciones[i] = new IncentivosMisVentasSeccionTablaDto
            {
                Codigo = s.Codigo,
                Titulo = s.Titulo,
                Orden = s.Orden,
                Lineas = lineasFiltradas
            };
        }
    }

    /// <summary>
    /// Indica si la línea corresponde a métricas que el cliente ya no consume (código estable o etiqueta de UI heredada).
    /// </summary>
    private static bool EsLineaMetricaExcluidaMisVentas(IncentivosMisVentasLineaMetricaDto linea)
    {
        ArgumentNullException.ThrowIfNull(linea);
        if (!string.IsNullOrEmpty(linea.Codigo) && CodigosLineaExcluidasMisVentas.Contains(linea.Codigo))
        {
            return true;
        }

        var concepto = linea.ConceptoCalculo?.Trim() ?? string.Empty;
        return string.Equals(concepto, ConceptoUiVentasAffinity, StringComparison.Ordinal)
               || string.Equals(concepto, ConceptoUiPuntosCobrados, StringComparison.Ordinal)
               || string.Equals(concepto, ConceptoUiNumeroEjecutivos, StringComparison.Ordinal)
               || string.Equals(concepto, ConceptoUiCumplimiento, StringComparison.Ordinal);
    }

    /// <summary>
    /// Construye la respuesta pivotada por meses y secciones de pantalla.
    /// </summary>
    /// <param name="salida">Salida del caso de uso (filas mensuales + totales).</param>
    /// <param name="solicitud">Solicitud enviada (periodo, fechas, filtros).</param>
    /// <param name="ciudad">Etiqueta región desde <see cref="IncentivosPorVentasConsultaEtiquetasGeografiaHelper"/>.</param>
    /// <param name="departamento">Etiqueta zona/agencia desde el mismo helper.</param>
    /// <param name="enriquecimiento">Tarjetas superiores y líneas de cobros por agrupación; por defecto listas vacías donde corresponda.</param>
    /// <returns>DTO listo para serializar en JSON.</returns>
    public static IncentivosMisVentasConsultarRespuestaDto Construir(
        ConsultarIncentivosPorAgenciaConsultaSalidaDto salida,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        string ciudad,
        string departamento,
        ParametrosEnriquecimientoConsultarRespuesta enriquecimiento = default)
    {
        ArgumentNullException.ThrowIfNull(salida);
        ArgumentNullException.ThrowIfNull(solicitud);

        var filasMensuales = salida.Filas
            .Where(f => !f.EsFilaTotales)
            .OrderBy(f => f.ReferenciaPrimerDiaMesCalendario ?? DateTime.MaxValue)
            .ToList();

        var columnas = ConstruirColumnasMes(filasMensuales);
        var secciones = new List<IncentivosMisVentasSeccionTablaDto>
        {
            ConstruirSeccionTablaPrincipal(
                filasMensuales,
                enriquecimiento.LineasCobrosAgrupacionMesActual,
                enriquecimiento.LineasCobrosAgrupacionMesesAnteriores),
            ConstruirSeccionPuntosYPolizas(filasMensuales),
            ConstruirSeccionVentasPropiasPuntos(filasMensuales),
            ConstruirSeccionIncentivosEstandar(filasMensuales),
            ConstruirSeccionTotalRecibir(filasMensuales)
        };

        QuitarLineasNoExponerEnMisVentas(secciones);

        return new IncentivosMisVentasConsultarRespuestaDto
        {
            Cabecera = ConstruirCabecera(solicitud, ciudad, departamento),
            TramosComisionMetaMensual = enriquecimiento.TramosComisionMetaMensual ?? Array.Empty<IncentivosMisVentasTramoComisionMetaDto>(),
            ReferenciasPuntosPorProducto = enriquecimiento.ReferenciasPuntosPorProducto ?? Array.Empty<IncentivosMisVentasProductoPuntosDto>(),
            ColumnasMes = columnas,
            Secciones = secciones,
            ConceptosCalculo = ConstruirConceptosCalculoClaveValor(secciones, columnas),
            TotalesPeriodo = null,
            Paginado = salida.Paginado
        };
    }

    /// <summary>
    /// Regenera <see cref="IncentivosMisVentasConsultarRespuestaDto.ConceptosCalculo"/> tras modificar celdas en <see cref="IncentivosMisVentasConsultarRespuestaDto.Secciones"/>.
    /// </summary>
    public static void SincronizarConceptosCalculoConSecciones(IncentivosMisVentasConsultarRespuestaDto respuesta)
    {
        ArgumentNullException.ThrowIfNull(respuesta);
        var secciones = respuesta.Secciones.ToList();
        QuitarLineasNoExponerEnMisVentas(secciones);
        respuesta.Secciones = secciones;
        respuesta.ConceptosCalculo = ConstruirConceptosCalculoClaveValor(respuesta.Secciones, respuesta.ColumnasMes);
    }

    /// <summary>
    /// Aplana secciones y líneas en entradas clave–valor con <c>valoresPorMes</c> indexado por <c>yyyy-MM</c>.
    /// </summary>
    private static List<IncentivosMisVentasConceptoCalculoClaveValorDto> ConstruirConceptosCalculoClaveValor(
        IReadOnlyList<IncentivosMisVentasSeccionTablaDto> secciones,
        IReadOnlyList<IncentivosMisVentasColumnaMesDto> columnasMes)
    {
        var salida = new List<IncentivosMisVentasConceptoCalculoClaveValorDto>();
        if (secciones == null || secciones.Count == 0)
        {
            return salida;
        }

        foreach (var seccion in secciones.OrderBy(s => s.Orden))
        {
            foreach (var linea in seccion.Lineas)
            {
                if (EsLineaMetricaExcluidaMisVentas(linea))
                {
                    continue;
                }

                salida.Add(CrearConceptoCalculoClaveValorDesdeLinea(seccion.Codigo, linea, columnasMes));
            }
        }

        return salida;
    }

    private static IncentivosMisVentasConceptoCalculoClaveValorDto CrearConceptoCalculoClaveValorDesdeLinea(
        string codigoSeccion,
        IncentivosMisVentasLineaMetricaDto linea,
        IReadOnlyList<IncentivosMisVentasColumnaMesDto> columnasMes)
    {
        var porMes = new Dictionary<string, IncentivosMisVentasCeldaMesDto>(StringComparer.Ordinal);
        var celdas = linea.CeldasPorMes;
        var n = Math.Min(columnasMes.Count, celdas.Count);
        for (var i = 0; i < n; i++)
        {
            var claveMes = columnasMes[i].Clave;
            if (string.IsNullOrEmpty(claveMes))
            {
                continue;
            }

            porMes[claveMes] = celdas[i];
        }

        return new IncentivosMisVentasConceptoCalculoClaveValorDto
        {
            Clave = linea.Codigo,
            ConceptoCalculo = linea.ConceptoCalculo,
            CodigoSeccion = codigoSeccion,
            FormatoValores = linea.FormatoValores,
            EsAlerta = linea.EsAlerta,
            PermiteDetalle = linea.PermiteDetalle,
            ValoresPorMes = porMes
        };
    }

    private static IncentivosMisVentasCabeceraDto ConstruirCabecera(
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        string ciudad,
        string departamento)
    {
        var partesUbicacion = new List<string>();
        if (!string.IsNullOrWhiteSpace(ciudad))
        {
            partesUbicacion.Add(ciudad.Trim());
        }

        if (!string.IsNullOrWhiteSpace(departamento))
        {
            partesUbicacion.Add(departamento.Trim());
        }

        return new IncentivosMisVentasCabeceraDto
        {
            SponsorNombre = string.Empty,
            UbicacionTexto = string.Join(" ", partesUbicacion),
            PeriodoTexto = solicitud.Periodo ?? string.Empty,
            TipoPeriodo = solicitud.TipoPeriodo,
            FechaInicio = solicitud.FechaInicio,
            FechaFin = solicitud.FechaFin,
            Ciudad = ciudad ?? string.Empty,
            Departamento = departamento ?? string.Empty
        };
    }

    private static List<IncentivosMisVentasColumnaMesDto> ConstruirColumnasMes(
        List<FilaTablaIncentivosPorAgenciaDto> filasMensuales)
    {
        var lista = new List<IncentivosMisVentasColumnaMesDto>(filasMensuales.Count);
        foreach (var fila in filasMensuales)
        {
            if (fila.ReferenciaPrimerDiaMesCalendario is not { } refMes)
            {
                lista.Add(new IncentivosMisVentasColumnaMesDto
                {
                    Clave = $"sin-fecha-{lista.Count}",
                    EtiquetaMes = fila.Mes.ToUpperInvariant(),
                    EtiquetaPeriodoTabla = fila.Mes,
                    Anio = 0,
                    Mes = 0
                });
                continue;
            }

            var etiquetaMes = refMes.ToString("MMMM", CulturaEtiquetaMes).ToUpperInvariant();
            lista.Add(new IncentivosMisVentasColumnaMesDto
            {
                Clave = $"{refMes.Year:0000}-{refMes.Month:00}",
                EtiquetaMes = etiquetaMes,
                EtiquetaPeriodoTabla = fila.Mes,
                Anio = refMes.Year,
                Mes = refMes.Month
            });
        }

        return lista;
    }

    private static IncentivosMisVentasSeccionTablaDto ConstruirSeccionTablaPrincipal(
        List<FilaTablaIncentivosPorAgenciaDto> filasMensuales,
        IReadOnlyList<IncentivosMisVentasLineaMetricaDto>? lineasCobrosAgrupacionMesActual,
        IReadOnlyList<IncentivosMisVentasLineaMetricaDto>? lineasCobrosAgrupacionMesesAnteriores)
    {
        var lineas = new List<IncentivosMisVentasLineaMetricaDto>
        {
            CrearLineaDecimal(
                CODIGO_META_AGENCIA_PUNTOS,
                "Meta agencia en PUNTOS",
                FORMATO_VALORES_ENTERO,
                filasMensuales,
                f => f.MetaPeriodo,
                permiteDetalle: false)
        };

        if (lineasCobrosAgrupacionMesActual is { Count: > 0 })
        {
            lineas.AddRange(lineasCobrosAgrupacionMesActual);
        }

        if (lineasCobrosAgrupacionMesesAnteriores is { Count: > 0 })
        {
            lineas.AddRange(lineasCobrosAgrupacionMesesAnteriores);
        }

        var lineaTotalPuntosAgencia = ConstruirLineaTotalPuntosAgenciaSumaCobrosAgrupacion(
            filasMensuales,
            lineasCobrosAgrupacionMesActual,
            lineasCobrosAgrupacionMesesAnteriores);
        if (lineaTotalPuntosAgencia != null)
        {
            lineas.Add(lineaTotalPuntosAgencia);
        }

        return new IncentivosMisVentasSeccionTablaDto
        {
            Codigo = CODIGO_SECCION_TABLA_PRINCIPAL,
            Titulo = "Tabla de incentivos",
            Orden = 1,
            Lineas = lineas
        };
    }

    /// <summary>
    /// Suma por mes todas las celdas numéricas de las líneas de cobros por agrupación (mes actual + meses anteriores).
    /// </summary>
    private static IncentivosMisVentasLineaMetricaDto? ConstruirLineaTotalPuntosAgenciaSumaCobrosAgrupacion(
        List<FilaTablaIncentivosPorAgenciaDto> filasMensuales,
        IReadOnlyList<IncentivosMisVentasLineaMetricaDto>? lineasMesActual,
        IReadOnlyList<IncentivosMisVentasLineaMetricaDto>? lineasMesesAnteriores)
    {
        var fuentes = new List<IncentivosMisVentasLineaMetricaDto>();
        if (lineasMesActual is { Count: > 0 })
        {
            fuentes.AddRange(lineasMesActual);
        }

        if (lineasMesesAnteriores is { Count: > 0 })
        {
            fuentes.AddRange(lineasMesesAnteriores);
        }

        if (fuentes.Count == 0 || filasMensuales.Count == 0)
        {
            return null;
        }

        var listasCeldasPorMes = fuentes.Select(linea => linea.CeldasPorMes).ToList();
        var n = filasMensuales.Count;
        var celdas = new List<IncentivosMisVentasCeldaMesDto>(n);
        for (var i = 0; i < n; i++)
        {
            decimal suma = 0;
            foreach (var lista in listasCeldasPorMes)
            {
                if (lista is null || i >= lista.Count)
                {
                    continue;
                }

                suma += lista[i].Numero ?? 0m;
            }

            celdas.Add(new IncentivosMisVentasCeldaMesDto { Numero = suma });
        }

        return new IncentivosMisVentasLineaMetricaDto
        {
            Codigo = CODIGO_TOTAL_PUNTOS_AGENCIA,
            ConceptoCalculo = "TOTAL PUNTOS AGENCIA",
            FormatoValores = FORMATO_VALORES_ENTERO,
            EsAlerta = false,
            PermiteDetalle = false,
            CeldasPorMes = celdas
        };
    }

    private static IncentivosMisVentasSeccionTablaDto ConstruirSeccionPuntosYPolizas(
        List<FilaTablaIncentivosPorAgenciaDto> filasMensuales)
    {
        var lineas = new List<IncentivosMisVentasLineaMetricaDto>
        {
            CrearLineaDecimal(
                CODIGO_TOTAL_PUNTOS_DIGITALIZADAS,
                "TOTAL PUNTOS PÓLIZAS DIGITALIZADAS",
                FORMATO_VALORES_ENTERO,
                filasMensuales,
                f => f.PuntosDigitalizadosPeriodo,
                permiteDetalle: true),
            CrearLineaDecimal(
                CODIGO_POLIZAS_NO_COBRADAS_PUNTOS,
                "Pólizas no cobradas",
                FORMATO_VALORES_DECIMAL,
                filasMensuales,
                IntentarPuntosNoCobradosEjecutivoUnico,
                permiteDetalle: false,
                esAlerta: true),
            CrearLineaDecimal(
                CODIGO_PUNTOS_NO_DIGITALIZADOS,
                "Pólizas no digitalizadas",
                FORMATO_VALORES_DECIMAL,
                filasMensuales,
                f => f.PuntosNoDigitalizadosPeriodo,
                permiteDetalle: false,
                esAlerta: true)
        };

        return new IncentivosMisVentasSeccionTablaDto
        {
            Codigo = CODIGO_SECCION_PUNTOS_POLIZAS,
            Titulo = "PÓLIZAS Y PUNTOS",
            Orden = 2,
            Lineas = lineas
        };
    }

    private static IncentivosMisVentasSeccionTablaDto ConstruirSeccionVentasPropiasPuntos(
        List<FilaTablaIncentivosPorAgenciaDto> filasMensuales)
    {
        var lineas = new List<IncentivosMisVentasLineaMetricaDto>
        {
            CrearLineaDecimal(CODIGO_EP_PROPIAS_ACTUAL, "Cobros EP ventas propias mes actual", FORMATO_VALORES_ENTERO, filasMensuales, _ => 0m, false),
            CrearLineaDecimal(CODIGO_EP_PROPIAS_ANTERIORES, "Cobros EP ventas propias meses anteriores", FORMATO_VALORES_ENTERO, filasMensuales, _ => 0m, false),
            CrearLineaDecimal(CODIGO_HP_PROPIAS_ACTUAL, "Cobros HP ventas propias mes actual", FORMATO_VALORES_ENTERO, filasMensuales, _ => 0m, false),
            CrearLineaDecimal(CODIGO_HP_PROPIAS_ANTERIORES, "Cobros HP ventas propias meses anteriores", FORMATO_VALORES_ENTERO, filasMensuales, _ => 0m, false)
        };

        return new IncentivosMisVentasSeccionTablaDto
        {
            Codigo = CODIGO_SECCION_VENTAS_PROPIAS,
            Titulo = "VENTAS PROPIAS EN PUNTOS",
            Orden = 3,
            Lineas = lineas
        };
    }

    private static IncentivosMisVentasSeccionTablaDto ConstruirSeccionIncentivosEstandar(
        List<FilaTablaIncentivosPorAgenciaDto> filasMensuales)
    {
        var celdas = new List<IncentivosMisVentasCeldaMesDto>(filasMensuales.Count);
        foreach (var fila in filasMensuales)
        {
            celdas.Add(new IncentivosMisVentasCeldaMesDto
            {
                EstadoCumple = ResolverEstadoIncentivoEstandar(fila)
            });
        }

        var linea = new IncentivosMisVentasLineaMetricaDto
        {
            Codigo = CODIGO_INCENTIVOS_ESTANDAR,
            ConceptoCalculo = "INCENTIVOS ESTÁNDAR",
            FormatoValores = FORMATO_VALORES_ESTADO_CUMPLE,
            EsAlerta = false,
            PermiteDetalle = false,
            CeldasPorMes = celdas
        };

        return new IncentivosMisVentasSeccionTablaDto
        {
            Codigo = CODIGO_SECCION_INCENTIVOS_ESTANDAR,
            Titulo = "INCENTIVOS ESTÁNDAR",
            Orden = 4,
            Lineas = new List<IncentivosMisVentasLineaMetricaDto> { linea }
        };
    }

    private static IncentivosMisVentasSeccionTablaDto ConstruirSeccionTotalRecibir(
        List<FilaTablaIncentivosPorAgenciaDto> filasMensuales)
    {
        var lineas = new List<IncentivosMisVentasLineaMetricaDto>
        {
            CrearLineaDecimal(
                CODIGO_TOTAL_RECIBIR,
                "TOTAL A RECIBIR",
                FORMATO_VALORES_MONEDA,
                filasMensuales,
                _ => 0m,
                permiteDetalle: false)
        };

        return new IncentivosMisVentasSeccionTablaDto
        {
            Codigo = CODIGO_SECCION_TOTAL_RECIBIR,
            Titulo = "TOTAL A RECIBIR",
            Orden = 5,
            Lineas = lineas
        };
    }

    private static IncentivosMisVentasLineaMetricaDto CrearLineaDecimal(
        string codigo,
        string concepto,
        string formatoValores,
        List<FilaTablaIncentivosPorAgenciaDto> filasMensuales,
        Func<FilaTablaIncentivosPorAgenciaDto, decimal?> obtenerValor,
        bool permiteDetalle,
        bool esAlerta = false)
    {
        var celdas = new List<IncentivosMisVentasCeldaMesDto>(filasMensuales.Count);
        foreach (var fila in filasMensuales)
        {
            celdas.Add(new IncentivosMisVentasCeldaMesDto { Numero = obtenerValor(fila) });
        }

        return new IncentivosMisVentasLineaMetricaDto
        {
            Codigo = codigo,
            ConceptoCalculo = concepto,
            FormatoValores = formatoValores,
            EsAlerta = esAlerta,
            PermiteDetalle = permiteDetalle,
            CeldasPorMes = celdas
        };
    }

    private static decimal? IntentarPuntosNoCobradosEjecutivoUnico(FilaTablaIncentivosPorAgenciaDto fila)
    {
        if (fila.Ventas == null || fila.Ventas.Count == 0)
        {
            return null;
        }

        var detalles = fila.Ventas
            .Where(v => string.Equals(v.Tipo, IncentivosPorAgenciaVentasMesTipoConstantes.Agencia, StringComparison.Ordinal)
                        && v.DetalleEjecutivo != null)
            .Select(v => v.DetalleEjecutivo!)
            .ToList();

        if (detalles.Count != 1)
        {
            return null;
        }

        return detalles[0].PuntosNoCobrados;
    }

    private static string? ResolverEstadoIncentivoEstandar(FilaTablaIncentivosPorAgenciaDto fila)
    {
        if (fila.MetaPeriodo <= 0)
        {
            return null;
        }

        if (fila.MetaPeriodoEsMetaEnPuntos)
        {
            return fila.PuntosCobradosPeriodo >= fila.MetaPeriodo ? "CUMPLE" : "NO_CUMPLE";
        }

        return fila.VentasPeriodo >= fila.MetaPeriodo ? "CUMPLE" : "NO_CUMPLE";
    }
}
