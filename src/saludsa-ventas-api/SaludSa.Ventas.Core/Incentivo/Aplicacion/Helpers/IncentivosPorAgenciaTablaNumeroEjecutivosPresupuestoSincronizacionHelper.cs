using System;
using System.Collections.Generic;
using System.Linq;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Asigna <see cref="FilaTablaIncentivosPorAgenciaDto.NumeroEjecutivos"/> desde la suma mensual de <c>NumeroVendedores</c> en <c>Incentivos.Presupuesto</c>
/// (por lugar y mes en base de datos; aquí se agrega por todos los lugares del filtro). Recalcula cumplimiento y la fila <c>TOTALES</c>.
/// </summary>
public static class IncentivosPorAgenciaTablaNumeroEjecutivosPresupuestoSincronizacionHelper
{
    /// <summary>
    /// Actualiza ejecutivos por mes y totales a partir del diccionario precargado desde presupuesto.
    /// </summary>
    /// <param name="filas">Filas de la tabla (incluida la de totales si existe).</param>
    /// <param name="sumaVendedoresPorMesCalendario">Suma de vendedores por (año, mes) del alcance geográfico.</param>
    public static void SincronizarNumeroEjecutivosDesdePresupuestoPorMes(
        List<FilaTablaIncentivosPorAgenciaDto> filas,
        IReadOnlyDictionary<(int Anio, int Mes), int>? sumaVendedoresPorMesCalendario)
    {
        ArgumentNullException.ThrowIfNull(filas);
        var porAnioMes = sumaVendedoresPorMesCalendario ?? new Dictionary<(int Anio, int Mes), int>();

        foreach (var fila in filas.Where(f => !f.EsFilaTotales))
        {
            if (fila.ReferenciaPrimerDiaMesCalendario is not { } refMes)
            {
                continue;
            }

            var clave = (refMes.Year, refMes.Month);
            fila.NumeroEjecutivos = porAnioMes.GetValueOrDefault(clave, 0);
            fila.Cumplimiento = CumplimientoIncentivosPorAgenciaFormateador.FormatearReglaDeTresParaFila(fila);
        }

        IncentivosPorAgenciaTablaTotalesHelper.AgregarOReemplazarFilaTotales(filas);
    }
}
