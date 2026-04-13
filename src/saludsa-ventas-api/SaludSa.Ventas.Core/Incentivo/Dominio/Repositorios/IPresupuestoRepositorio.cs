using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Core.Incentivo.Dominio.Repositorios;

/// <summary>
/// Lectura de presupuestos de incentivos (<c>Incentivos.Presupuesto</c>).
/// </summary>
public interface IPresupuestoRepositorio
{
    /// <summary>
    /// Suma <c>NumeroVendedores</c> por mes calendario para la compañía y los lugares indicados (registros activos y no eliminados).
    /// </summary>
    /// <param name="idCompania">Identificador de compañía alineado con la consulta de ventas (<c>IdTenant</c> / <c>Ventas.IdCompania</c>).</param>
    /// <param name="idsLugar">Conjunto de lugares del alcance geográfico (zonificación de la solicitud).</param>
    /// <param name="fechaInicioRango">Fecha de inicio del rango; se usa el primer día de su mes.</param>
    /// <param name="fechaFinRango">Fecha de fin del rango; se usa el primer día de su mes.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>
    /// Diccionario (año, mes) → suma de <c>NumeroVendedores</c>. Los meses sin filas en presupuesto no aparecen como clave.
    /// </returns>
    Task<IReadOnlyDictionary<(int Anio, int Mes), int>> SumarNumeroVendedoresActivosPorMesCalendarioAsync(
        Guid idCompania,
        IReadOnlyList<Guid> idsLugar,
        DateTime fechaInicioRango,
        DateTime fechaFinRango,
        CancellationToken cancellationToken = default);
}
