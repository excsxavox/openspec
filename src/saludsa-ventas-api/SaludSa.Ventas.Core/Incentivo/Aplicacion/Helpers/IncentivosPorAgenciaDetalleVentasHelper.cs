using System.Globalization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Decide el modo de la colección <c>ventas</c>: detalle por ejecutivo o resumen por lugar (<c>tipo</c> <c>Agencia</c> en la respuesta).
/// Resumen por lugar solo cuando el cliente envía filtro concreto en <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.Agencia"/>
/// y <c>agencia</c> no figura en <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.SeleccionadoTodos"/>.
/// </summary>
public static class IncentivosPorAgenciaDetalleVentasHelper
{
    private const string CLAVE_NIVEL_AGENCIA_SELECCIONADO_TODOS = "agencia";
    private const string VALOR_FILTRO_TODAS_AGENCIA = "Todas";
    private const string CLAVE_LOG_FLUJO_VENTAS = "FlujoVentas";
    private const string VALOR_FLUJO_EJECUTIVO = "Ejecutivo";
    private const string VALOR_FLUJO_RESUMEN_AGENCIA = "ResumenAgencia";
    private const string CLAVE_LOG_MOTIVO_REGLA = "MotivoRegla";
    private const string MOTIVO_ID_LUGAR_GUID = "IdLugar_con_GUID_valido";
    private const string MOTIVO_SELECCIONADO_TODOS_AGENCIA = "SeleccionadoTodos_incluye_agencia";
    private const string MOTIVO_SIN_AGENCIA_CONCRETA = "Agencia_sin_valores_concretos";
    private const string MOTIVO_RESUMEN_AGENCIA_CONCRETA = "Agencia_concreta_y_agencia_no_en_SeleccionadoTodos";

    /// <summary>
    /// Indica si <c>ventas</c> debe ser detalle por ejecutivo: <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.IdLugar"/> con GUID;
    /// o <c>agencia</c> en <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.SeleccionadoTodos"/> (p. ej. «seleccionar todas» en cascada aunque vengan muchos ids en <c>agencia</c>);
    /// o ausencia de filtro concreto en <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.Agencia"/>.
    /// </summary>
    /// <param name="solicitud">Solicitud de consulta.</param>
    /// <returns><see langword="true"/> si aplica detalle por ejecutivo.</returns>
    public static bool DebeIncluirListaVentasPorEjecutivo(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        if (TieneIdLugarGuidValido(solicitud.IdLugar))
        {
            return true;
        }

        if (SeleccionadoTodosIncluyeNivelAgencia(solicitud.SeleccionadoTodos))
        {
            return true;
        }

        return !ListaAgenciaTieneValoresConcretos(solicitud.Agencia);
    }

    /// <summary>
    /// Indica si en <c>ventas</c> debe enviarse el resumen por agencia (un renglón por lugar).
    /// </summary>
    /// <param name="solicitud">Solicitud de consulta.</param>
    /// <returns><see langword="true"/> si debe usarse resumen por agencia.</returns>
    public static bool DebeIncluirResumenVentasPorAgencia(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        return !DebeIncluirListaVentasPorEjecutivo(solicitud);
    }

    /// <summary>
    /// Propiedades para registro de diagnóstico del flujo de <c>ventas</c> y criterios evaluados (p. ej. vía <see cref="SaludSa.Compartido.Logging.Abstractions.ILoggerPort"/>).
    /// </summary>
    /// <param name="solicitud">Solicitud de consulta.</param>
    /// <returns>Diccionario clave-valor serializable en logs.</returns>
    public static Dictionary<string, string> ConstruirPropiedadesDiagnosticoFlujoVentas(
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        var ejecutivo = DebeIncluirListaVentasPorEjecutivo(solicitud);
        var motivo = ejecutivo ? DescribirMotivoFlujoEjecutivo(solicitud) : MOTIVO_RESUMEN_AGENCIA_CONCRETA;
        return new Dictionary<string, string>
        {
            { CLAVE_LOG_FLUJO_VENTAS, ejecutivo ? VALOR_FLUJO_EJECUTIVO : VALOR_FLUJO_RESUMEN_AGENCIA },
            { CLAVE_LOG_MOTIVO_REGLA, motivo },
            {
                "IdLugarGuidValido",
                TieneIdLugarGuidValido(solicitud.IdLugar).ToString(CultureInfo.InvariantCulture)
            },
            {
                "SeleccionadoTodosIncluyeAgencia",
                SeleccionadoTodosIncluyeNivelAgencia(solicitud.SeleccionadoTodos).ToString(CultureInfo.InvariantCulture)
            },
            {
                "AgenciaTieneValoresConcretos",
                ListaAgenciaTieneValoresConcretos(solicitud.Agencia).ToString(CultureInfo.InvariantCulture)
            },
            { "CantidadIdLugar", (solicitud.IdLugar?.Count ?? 0).ToString(CultureInfo.InvariantCulture) },
            { "CantidadAgencia", (solicitud.Agencia?.Count ?? 0).ToString(CultureInfo.InvariantCulture) },
            {
                "SeleccionadoTodos",
                solicitud.SeleccionadoTodos == null || solicitud.SeleccionadoTodos.Count == 0
                    ? string.Empty
                    : string.Join(',', solicitud.SeleccionadoTodos)
            }
        };
    }

    private static string DescribirMotivoFlujoEjecutivo(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        if (TieneIdLugarGuidValido(solicitud.IdLugar))
        {
            return MOTIVO_ID_LUGAR_GUID;
        }

        if (SeleccionadoTodosIncluyeNivelAgencia(solicitud.SeleccionadoTodos))
        {
            return MOTIVO_SELECCIONADO_TODOS_AGENCIA;
        }

        return MOTIVO_SIN_AGENCIA_CONCRETA;
    }

    private static bool SeleccionadoTodosIncluyeNivelAgencia(List<string>? seleccionadoTodos)
    {
        if (seleccionadoTodos == null || seleccionadoTodos.Count == 0)
        {
            return false;
        }

        foreach (var item in seleccionadoTodos)
        {
            if (string.IsNullOrWhiteSpace(item))
            {
                continue;
            }

            if (item.Trim().Equals(CLAVE_NIVEL_AGENCIA_SELECCIONADO_TODOS, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ListaAgenciaTieneValoresConcretos(List<string>? agencia)
    {
        if (agencia == null || agencia.Count == 0)
        {
            return false;
        }

        foreach (var item in agencia)
        {
            if (string.IsNullOrWhiteSpace(item))
            {
                continue;
            }

            var t = item.Trim();
            if (t.Equals(VALOR_FILTRO_TODAS_AGENCIA, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    private static bool TieneIdLugarGuidValido(List<string>? idLugar)
    {
        if (idLugar == null || idLugar.Count == 0)
        {
            return false;
        }

        foreach (var id in idLugar)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                continue;
            }

            if (Guid.TryParse(id.AsSpan().Trim(), out var g) && g != Guid.Empty)
            {
                return true;
            }
        }

        return false;
    }
}
