using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Decide si la respuesta de incentivos por agencia debe incluir la lista <c>ventas</c> (detalle por ejecutivo).
/// </summary>
public static class IncentivosPorAgenciaDetalleVentasHelper
{
    private const string ValorFiltroTodas = "Todas";

    /// <summary>
    /// Indica si se solicitó filtro concreto de agencia/lugar: <c>idLugar</c> con GUID válido y/o lista <c>agencia</c> distinta de vacío y de «Todas».
    /// </summary>
    public static bool DebeIncluirListaVentasPorEjecutivo(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        if (TieneIdLugarGuidValido(solicitud.IdLugar))
        {
            return true;
        }

        return ListaAgenciaTieneValoresConcretos(solicitud.Agencia);
    }

    /// <summary>
    /// Indica si en <c>ventas</c> debe enviarse el resumen por agencia (un renglón por lugar filtrado), típico cuando no hay
    /// filtro explícito de agencia ni <c>idLugar</c> (solo región/zona).
    /// </summary>
    public static bool DebeIncluirResumenVentasPorAgencia(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        return !DebeIncluirListaVentasPorEjecutivo(solicitud);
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
            if (t.Equals(ValorFiltroTodas, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return true;
        }

        return false;
    }
}
