using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Alinea <see cref="FilaTablaIncentivosPorAgenciaDto.VentasDigitalizadasPeriodo"/> con el subconjunto del universo CUB precargado
/// que tiene documento activo en <c>Ventas.Documentos</c> con <c>NumeroCertificado</c> no blanco (misma referencia de mes que el helper CUB).
/// </summary>
public static class IncentivosPorAgenciaTablaVentasDigitalizadasSincronizacionHelper
{
    /// <summary>
    /// Por cada mes en <paramref name="agrupadasPorMes"/>, cuenta filas cuyo <c>IdVentas</c> está en <paramref name="idsVentasConNumeroCertificadoEnDocumentos"/>.
    /// Vuelve a armar la fila <c>TOTALES</c> para incluir <see cref="FilaTablaIncentivosPorAgenciaDto.VentasDigitalizadasPeriodo"/>.
    /// </summary>
    /// <param name="filas">Filas de la tabla (tras sincronizar CUB u orden equivalente).</param>
    /// <param name="agrupadasPorMes">Misma precarga CUB por mes que alimenta <see cref="FilaTablaIncentivosPorAgenciaDto.VentasPeriodo"/>.</param>
    /// <param name="idsVentasConNumeroCertificadoEnDocumentos">Salida de <c>ObtenerIdsVentasConNumeroCertificadoEnDocumentosActivosAsync</c> sobre los <c>IdVentas</c> del merge CUB en precarga.</param>
    public static void SincronizarVentasDigitalizadasPeriodoDesdePrecarga(
        List<FilaTablaIncentivosPorAgenciaDto> filas,
        IReadOnlyList<VentasPrimeraCuotaCubPorMesLectura>? agrupadasPorMes,
        IReadOnlySet<Guid>? idsVentasConNumeroCertificadoEnDocumentos)
    {
        ArgumentNullException.ThrowIfNull(filas);
        if (agrupadasPorMes == null || agrupadasPorMes.Count == 0)
        {
            return;
        }

        var idsConCertificado = idsVentasConNumeroCertificadoEnDocumentos ?? new HashSet<Guid>();
        var porAnioMes = agrupadasPorMes.ToDictionary(
            g => (g.PrimerDiaMesCalendario.Year, g.PrimerDiaMesCalendario.Month),
            g => (decimal)g.Filas.Count(f => idsConCertificado.Contains(f.IdVentas)));

        foreach (var fila in filas.Where(f => !f.EsFilaTotales))
        {
            if (fila.ReferenciaPrimerDiaMesCalendario is not { } refMes)
            {
                continue;
            }

            var clave = (refMes.Year, refMes.Month);
            if (porAnioMes.TryGetValue(clave, out var cantidad))
            {
                fila.VentasDigitalizadasPeriodo = cantidad;
            }
        }

        IncentivosPorAgenciaTablaTotalesHelper.AgregarOReemplazarFilaTotales(filas);
    }
}
