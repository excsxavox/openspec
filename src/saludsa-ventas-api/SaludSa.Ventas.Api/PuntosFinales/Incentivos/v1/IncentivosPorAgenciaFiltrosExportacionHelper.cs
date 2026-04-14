using System.Globalization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Construye el diccionario de filtros aplicados para la cabecera del Excel de exportación de incentivos por agencia.
/// </summary>
public static class IncentivosPorAgenciaFiltrosExportacionHelper
{
    private const string ClaveIdTenant = "Id tenant";
    private const string ClaveIdAffinity = "Id affinity";
    private const string ClaveIdCompania = "Id compañía";
    private const string ClavePeriodo = "Periodo";
    private const string ClaveTipoPeriodo = "Tipo periodo";
    private const string ClaveFechaInicio = "Fecha inicio";
    private const string ClaveFechaFin = "Fecha fin";
    private const string ClaveRegion = "Región";
    private const string ClaveZona = "Zona";
    private const string ClaveAgencia = "Agencia";
    private const string ClaveSeleccionadoTodos = "Seleccionado todos";
    private const string ClaveIdLugar = "Id lugar";

    /// <summary>
    /// Arma textos legibles a partir de la misma solicitud que usa <c>POST consultar</c>.
    /// </summary>
    public static Dictionary<string, string> Construir(ConsultarIncentivosPorAgenciaRequest solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        var cultura = CultureInfo.GetCultureInfo("es-ES");
        var d = new Dictionary<string, string>();

        AgregarSiHayTexto(d, ClaveIdTenant, solicitud.IdTenant);
        AgregarSiHayTexto(d, ClaveIdAffinity, solicitud.IdAffinity);
        AgregarSiHayTexto(d, ClaveIdCompania, solicitud.IdCompania ?? solicitud.CompaniaId);
        AgregarSiHayTexto(d, ClavePeriodo, solicitud.Periodo);
        AgregarSiHayTexto(d, ClaveTipoPeriodo, solicitud.TipoPeriodo);

        if (solicitud.FechaInicio.HasValue)
        {
            d[ClaveFechaInicio] = solicitud.FechaInicio.Value.ToString("d", cultura);
        }

        if (solicitud.FechaFin.HasValue)
        {
            d[ClaveFechaFin] = solicitud.FechaFin.Value.ToString("d", cultura);
        }

        AgregarLista(d, ClaveRegion, solicitud.Region);
        AgregarLista(d, ClaveZona, solicitud.Zona);
        AgregarLista(d, ClaveAgencia, solicitud.Agencia);
        AgregarLista(d, ClaveSeleccionadoTodos, solicitud.SeleccionadoTodos);
        AgregarLista(d, ClaveIdLugar, solicitud.IdLugar);

        return d;
    }

    private static void AgregarSiHayTexto(Dictionary<string, string> destino, string clave, string? valor)
    {
        if (!string.IsNullOrWhiteSpace(valor))
        {
            destino[clave] = valor.Trim();
        }
    }

    private static void AgregarLista(Dictionary<string, string> destino, string clave, List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
        {
            return;
        }

        var partes = valores.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).ToList();
        if (partes.Count == 0)
        {
            return;
        }

        destino[clave] = string.Join(", ", partes);
    }
}
