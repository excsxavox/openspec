using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using Zv = SaludSa.Ventas.Core.ZonificacionVenta.Entidades;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Reglas de agregación de ventas de equipo (COMISIONA/VENDEDOR) bajo el gerente en informes de incentivos por puntos
/// cuando el código de perfil del informe es gerente y la raíz no incluye el flujo vendedor (p. ej. GERENTE o GERENTE, COMISIONA).
/// </summary>
public static class IncentivosPuntosGerenteAgregacionHelper
{
    /// <summary>
    /// Indica si el informe de incentivos por puntos debe tratarse como gerente sin flujo vendedor en la raíz
    /// (agregación bajo gerente, lugares amplios y filas con cero ventas cuando no hay CUB).
    /// </summary>
    /// <param name="perfiles">Opcional; reservado para compatibilidad. El criterio principal es <paramref name="codigoPerfilRaiz"/>.</param>
    /// <param name="codigoPerfilRaiz">Código de perfil raíz del informe (ej. GERENTE, GERENTE, COMISIONA).</param>
    /// <returns><see langword="true"/> si aplica el tratamiento gerente.</returns>
    public static bool DebeAgregarVentasEquipoBajoAgregadoGerente(
        IReadOnlyList<PerfilIncentivoExportacionEntrada>? perfiles,
        string? codigoPerfilRaiz)
    {
        _ = perfiles;
        return EsInformeGerenteIncentivosPuntosSinFlujoVendedor(codigoPerfilRaiz);
    }

    /// <summary>
    /// Indica si la raíz del informe incluye GERENTE y no incluye el token de flujo VENDEDOR.
    /// </summary>
    public static bool EsInformeGerenteIncentivosPuntosSinFlujoVendedor(string? codigoPerfilRaiz) =>
        IncentivosVentasResumenFiltrosHelper.EsPerfilGerenteInforme(codigoPerfilRaiz)
        && !IncentivosVentasPerfilesZonificacionHelper.RaizIncluyeFlujoVendedor(codigoPerfilRaiz);

    /// <summary>
    /// Resuelve el identificador de persona bajo el cual se agrega la venta (gerente del equipo o el vendedor original).
    /// </summary>
    /// <param name="zonas">Zonificación de la compañía en el alcance del informe.</param>
    /// <param name="idCompania">Identificador de compañía.</param>
    /// <param name="idVendedorVenta">Vendedor de la venta.</param>
    /// <param name="idLugarVenta">Lugar de la venta.</param>
    /// <param name="fechaVenta">Fecha de referencia (venta o primer día del mes procesado).</param>
    /// <param name="idsGerentesEnAlcance">Gerentes explícitos o inferidos por lugares del informe.</param>
    /// <returns>Identificador del gerente que agrupa la venta, o <paramref name="idVendedorVenta"/> si no aplica.</returns>
    public static Guid ResolverIdVendedorAgregadoGerenteIncentivosPuntos(
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        Guid idCompania,
        Guid idVendedorVenta,
        Guid idLugarVenta,
        DateTime fechaVenta,
        IReadOnlyList<Guid> idsGerentesEnAlcance)
    {
        if (idsGerentesEnAlcance.Count == 0)
            return idVendedorVenta;

        foreach (var idGerente in idsGerentesEnAlcance)
        {
            if (idGerente == Guid.Empty)
                continue;

            if (IncentivosVentasZonificacionHelper.VentaCuentaComoPropioGerenteEnRolGerente(
                    zonas,
                    idCompania,
                    idGerente,
                    idVendedorVenta,
                    idLugarVenta,
                    fechaVenta))
                return idGerente;

            if (IncentivosVentasZonificacionHelper.VentaCuentaComoEquipoDeGerenteIncentivosVentas(
                    zonas,
                    idCompania,
                    idGerente,
                    idVendedorVenta,
                    idLugarVenta,
                    fechaVenta))
                return idGerente;
        }

        return idVendedorVenta;
    }

    /// <summary>
    /// Lista de gerentes del alcance del informe: explícitos en la solicitud o inferidos por lugares y período.
    /// </summary>
    /// <param name="idsGerentesExplicitos">Identificadores parseados desde <c>Gerentes</c> de la solicitud.</param>
    /// <param name="zonas">Zonificación para inferencia por lugar.</param>
    /// <param name="idCompania">Compañía del informe.</param>
    /// <param name="idsLugar">Lugares del informe.</param>
    /// <param name="fechaInicioInforme">Inicio del período (inclusive).</param>
    /// <param name="fechaFinInformeExcl">Fin exclusivo del período.</param>
    /// <returns>Lista ordenada y sin duplicados.</returns>
    public static List<Guid> ResolverIdsGerentesAlcanceIncentivosPuntos(
        IReadOnlyList<Guid> idsGerentesExplicitos,
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        Guid idCompania,
        IReadOnlyList<Guid> idsLugar,
        DateTime fechaInicioInforme,
        DateTime fechaFinInformeExcl)
    {
        var sinVacios = idsGerentesExplicitos.Where(g => g != Guid.Empty).Distinct().ToList();
        if (sinVacios.Count > 0)
            return sinVacios.OrderBy(x => x).ToList();

        return IncentivosVentasZonificacionHelper.ObtenerIdsGerentesPorLugaresEnPeriodo(
                zonas,
                idCompania,
                idsLugar,
                fechaInicioInforme,
                fechaFinInformeExcl)
            .OrderBy(x => x)
            .ToList();
    }
}
