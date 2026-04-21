using System.Globalization;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Asigna <see cref="FilaTablaIncentivosPorAgenciaDto.MetaPeriodo"/> con <c>CMP_NUMERO_METAS</c> (valor unitario × <see cref="FilaTablaIncentivosPorAgenciaDto.NumeroEjecutivos"/>)
/// eligiendo por cada mes la fila de parámetro con <c>VigenciaHasta</c> nula y <c>VigenciaDesde</c> más reciente que aplique al mes.
/// </summary>
public static class IncentivosPorAgenciaTablaMetaCmpNumeroMetasHelper
{
    private const string SubcadenaNombrePerfilAsesor = "asesor";
    private const string SubcadenaDescripcionAsesor = "ASESOR";

    /// <summary>
    /// Filtra parámetros al perfil asesor: por <paramref name="idPerfilAsesor"/> si viene informado; si no, por <c>Descripcion</c> que contenga «ASESOR».
    /// </summary>
    public static List<ParametroIncentivoDto> FiltrarParametrosPerfilAsesor(
        IReadOnlyList<ParametroIncentivoDto> parametros,
        Guid? idPerfilAsesor)
    {
        ArgumentNullException.ThrowIfNull(parametros);
        if (parametros.Count == 0)
        {
            return new List<ParametroIncentivoDto>();
        }

        if (idPerfilAsesor.HasValue && idPerfilAsesor.Value != Guid.Empty)
        {
            return parametros.Where(p => p.IdPerfil == idPerfilAsesor).ToList();
        }

        return parametros
            .Where(p => p.Descripcion.Contains(SubcadenaDescripcionAsesor, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    /// <summary>
    /// Recorre <paramref name="idsPerfilDistintos"/> y devuelve el primero cuyo nombre (API Perfil) contiene «asesor» (insensible a mayúsculas).
    /// </summary>
    public static async Task<Guid?> ResolverIdPerfilAsesorPorNombreAsync(
        IEnumerable<Guid> idsPerfilDistintos,
        IObtenerNombresPerfilesPorIds obtenerNombresPerfilesPorIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(obtenerNombresPerfilesPorIds);
        var ids = idsPerfilDistintos.Where(id => id != Guid.Empty).Distinct().ToList();
        if (ids.Count == 0)
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var mapa = await obtenerNombresPerfilesPorIds
            .ObtenerNombresPerfilesAsync(ids, cancellationToken)
            .ConfigureAwait(false);

        foreach (var idPerfil in ids)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!mapa.TryGetValue(idPerfil, out var nombre))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(nombre)
                && nombre.Contains(SubcadenaNombrePerfilAsesor, StringComparison.OrdinalIgnoreCase))
            {
                return idPerfil;
            }
        }

        return null;
    }

    /// <summary>
    /// Por cada mes, toma el parámetro vigente (máximo <c>VigenciaDesde</c> ≤ último día del mes, <c>VigenciaHasta</c> nula) y asigna meta y cumplimiento.
    /// </summary>
    public static void AplicarMetaCmpNumeroMetasPorMesRecalcularCumplimientoYTotales(
        List<FilaTablaIncentivosPorAgenciaDto> filas,
        IReadOnlyList<ParametroIncentivoDto> parametrosAsesor)
    {
        ArgumentNullException.ThrowIfNull(filas);
        ArgumentNullException.ThrowIfNull(parametrosAsesor);
        if (parametrosAsesor.Count == 0)
        {
            return;
        }

        foreach (var fila in filas.Where(f => !f.EsFilaTotales))
        {
            if (fila.ReferenciaPrimerDiaMesCalendario is not { } refMes)
            {
                continue;
            }

            var diasMes = DateTime.DaysInMonth(refMes.Year, refMes.Month);
            var ultimoDiaMes = DateOnly.FromDateTime(
                new DateTime(refMes.Year, refMes.Month, diasMes, 0, 0, 0, refMes.Kind));

            var elegido = parametrosAsesor
                .Where(p =>
                    p.VigenciaDesde <= ultimoDiaMes
                    && p.VigenciaHasta == null)
                .OrderByDescending(p => p.VigenciaDesde)
                .FirstOrDefault();

            if (elegido == null)
            {
                continue;
            }

            if (!decimal.TryParse(
                    elegido.Valor.Trim(),
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out var metaUnitaria))
            {
                continue;
            }

            fila.MetaPeriodoEsMetaEnPuntos = false;
            fila.MetaPeriodo = metaUnitaria * fila.NumeroEjecutivos;
            fila.Cumplimiento = CumplimientoIncentivosPorAgenciaFormateador.FormatearReglaDeTresParaFila(fila);
        }

        IncentivosPorAgenciaTablaTotalesHelper.AgregarOReemplazarFilaTotales(filas);
    }
}
