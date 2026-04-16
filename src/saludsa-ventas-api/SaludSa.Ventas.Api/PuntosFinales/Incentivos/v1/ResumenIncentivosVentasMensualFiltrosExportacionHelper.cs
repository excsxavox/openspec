using System.Globalization;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Construye el diccionario de filtros aplicados para la cabecera del Excel de exportación del resumen mensual de incentivos por ventas.
/// </summary>
public static class ResumenIncentivosVentasMensualFiltrosExportacionHelper
{
    private const string ClaveIdCompania = "Id compañía";
    private const string ClaveFechaInicio = "Fecha inicio";
    private const string ClaveFechaFin = "Fecha fin";
    private const string ClaveCodigoPerfil = "Código perfil";
    private const string ClaveVendedores = "Vendedores";
    private const string ClaveGerentes = "Gerentes";
    private const string ClaveLugar = "Lugar";
    private const string ClaveCodigoIncentivoParametros = "Código incentivo parámetros";

    /// <summary>
    /// Arma textos legibles a partir de la misma solicitud que usa <c>POST consultar</c> (exportación sin paginación).
    /// </summary>
    /// <param name="solicitud">Solicitud HTTP materializada.</param>
    /// <returns>Pares etiqueta-valor para la cabecera del reporte.</returns>
    public static Dictionary<string, string> Construir(ConsultarResumenIncentivosVentasMensualRequest solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        var cultura = CultureInfo.GetCultureInfo("es-ES");
        var d = new Dictionary<string, string>();

        AgregarSiHayTexto(d, ClaveIdCompania, solicitud.IdCompania);

        d[ClaveFechaInicio] = solicitud.FechaInicio.ToString("d", cultura);
        d[ClaveFechaFin] = solicitud.FechaFin.ToString("d", cultura);

        AgregarSiHayTexto(d, ClaveCodigoPerfil, solicitud.CodigoPerfil);
        AgregarGuids(d, ClaveVendedores, solicitud.Vendedores);
        AgregarGuids(d, ClaveGerentes, solicitud.Gerentes);
        AgregarGuids(d, ClaveLugar, solicitud.Lugar);
        AgregarSiHayTexto(d, ClaveCodigoIncentivoParametros, solicitud.CodigoIncentivoParametros);

        return d;
    }

    private static void AgregarSiHayTexto(Dictionary<string, string> destino, string clave, string? valor)
    {
        if (!string.IsNullOrWhiteSpace(valor))
        {
            destino[clave] = valor.Trim();
        }
    }

    private static void AgregarGuids(Dictionary<string, string> destino, string clave, List<Guid>? valores)
    {
        if (valores == null || valores.Count == 0)
        {
            return;
        }

        destino[clave] = string.Join(", ", valores.Select(g => g.ToString()));
    }
}
