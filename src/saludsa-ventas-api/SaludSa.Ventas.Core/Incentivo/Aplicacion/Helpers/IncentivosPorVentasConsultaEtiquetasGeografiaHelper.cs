using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Construye etiquetas <c>Ciudad</c> y <c>Departamento</c> para la respuesta de
/// <c>api/ventas/v1/incentivos-por-ventas/consultar</c> a partir de los filtros geográficos enviados en la solicitud
/// (mismos criterios que la pantalla «Ventas realizadas»).
/// </summary>
public static class IncentivosPorVentasConsultaEtiquetasGeografiaHelper
{
    /// <summary>
    /// Une textos de <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.Region"/> como ciudad
    /// y <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.Zona"/> o <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.Agencia"/> como departamento.
    /// </summary>
    /// <param name="solicitud">Solicitud de consulta; si es <c>null</c> devuelve cadenas vacías.</param>
    /// <returns>Tupla ciudad, departamento para mostrar en cabecera de tabla.</returns>
    public static (string Ciudad, string Departamento) ResolverCiudadYDepartamentoDesdeSolicitud(
        ConsultarIncentivosPorAgenciaSolicitudDto? solicitud)
    {
        if (solicitud == null)
        {
            return (string.Empty, string.Empty);
        }

        var ciudad = UnirValoresFiltroMostrables(solicitud.Region);
        var departamento = UnirValoresFiltroMostrables(solicitud.Zona);
        if (string.IsNullOrWhiteSpace(departamento))
        {
            departamento = UnirValoresFiltroMostrables(solicitud.Agencia, excluirTodas: true);
        }

        return (ciudad.Trim(), departamento.Trim());
    }

    private static string UnirValoresFiltroMostrables(
        IReadOnlyList<string>? valores,
        bool excluirTodas = false)
    {
        if (valores == null || valores.Count == 0)
        {
            return string.Empty;
        }

        var partes = new List<string>();
        foreach (var raw in valores)
        {
            var t = raw?.Trim() ?? string.Empty;
            if (t.Length == 0)
            {
                continue;
            }

            if (excluirTodas
                && string.Equals(t, IncentivosPorAgenciaFiltroGeograficoConstantes.ValorTextoSeleccionTodas, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            partes.Add(t);
        }

        if (partes.Count == 0)
        {
            return string.Empty;
        }

        return string.Join(", ", partes.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(s => s, StringComparer.OrdinalIgnoreCase));
    }
}
