using System.Globalization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Decide el modo de la colección <c>ventas</c>: detalle por vendedor (<c>tipo</c> JSON <c>Agencia</c>) o resumen por sucursal (<c>tipo</c> JSON <c>Ejecutivo</c>).
/// Solo entra el filtro <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.Agencia"/> y <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.SeleccionadoTodos"/> (no <c>idLugar</c> ni <c>region</c>).
/// Resumen (<c>Ejecutivo</c>): sin valores concretos en <c>agencia</c>, o con valores concretos y <c>seleccionadoTodos</c> incluye <c>agencia</c>.
/// Detalle (<c>Agencia</c>): valores concretos en <c>agencia</c> y <c>seleccionadoTodos</c> no incluye <c>agencia</c>.
/// </summary>
public static class IncentivosPorAgenciaDetalleVentasHelper
{
    private const string CLAVE_NIVEL_AGENCIA_SELECCIONADO_TODOS = "agencia";
    private const string VALOR_FILTRO_TODAS_AGENCIA = "Todas";
    private const string CLAVE_LOG_FLUJO_VENTAS = "FlujoVentas";
    private const string VALOR_FLUJO_DETALLE_VENDEDOR = "DetallePorVendedor";
    private const string VALOR_FLUJO_RESUMEN_SUCURSAL = "ResumenPorSucursal";
    private const string CLAVE_LOG_MOTIVO_REGLA = "MotivoRegla";
    private const string MOTIVO_RESUMEN_SIN_AGENCIA_CONCRETA = "Sin_agencia_concreta_resumen_Ejecutivo";
    private const string MOTIVO_RESUMEN_AGENCIA_Y_TODOS_AGENCIA = "Agencia_concreta_y_SeleccionadoTodos_incluye_agencia_resumen_Ejecutivo";
    private const string MOTIVO_DETALLE_AGENCIA_SIN_TODOS = "Agencia_concreta_SeleccionadoTodos_sin_agencia_detalle_Agencia";

    /// <summary>
    /// Indica si <c>ventas</c> debe ser detalle por vendedor (<c>tipo</c> JSON <c>Agencia</c>):
    /// hay valores concretos en <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.Agencia"/> y <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.SeleccionadoTodos"/> no incluye el nivel <c>agencia</c>.
    /// </summary>
    /// <param name="solicitud">Solicitud de consulta.</param>
    /// <returns><see langword="true"/> si aplica detalle por ejecutivo.</returns>
    public static bool DebeIncluirListaVentasPorEjecutivo(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        if (!ListaAgenciaTieneValoresConcretos(solicitud.Agencia))
        {
            return false;
        }

        return !SeleccionadoTodosIncluyeNivelAgencia(solicitud.SeleccionadoTodos);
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
        var detallePorVendedor = DebeIncluirListaVentasPorEjecutivo(solicitud);
        var motivo = DescribirMotivoFlujoVentas(solicitud, detallePorVendedor);
        return new Dictionary<string, string>
        {
            { CLAVE_LOG_FLUJO_VENTAS, detallePorVendedor ? VALOR_FLUJO_DETALLE_VENDEDOR : VALOR_FLUJO_RESUMEN_SUCURSAL },
            {
                "TipoJsonVentas",
                detallePorVendedor
                    ? IncentivosPorAgenciaVentasMesTipoConstantes.Agencia
                    : IncentivosPorAgenciaVentasMesTipoConstantes.Ejecutivo
            },
            { CLAVE_LOG_MOTIVO_REGLA, motivo },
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

    private static string DescribirMotivoFlujoVentas(
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        bool detallePorVendedor)
    {
        if (detallePorVendedor)
        {
            return MOTIVO_DETALLE_AGENCIA_SIN_TODOS;
        }

        if (!ListaAgenciaTieneValoresConcretos(solicitud.Agencia))
        {
            return MOTIVO_RESUMEN_SIN_AGENCIA_CONCRETA;
        }

        return MOTIVO_RESUMEN_AGENCIA_Y_TODOS_AGENCIA;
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
}
