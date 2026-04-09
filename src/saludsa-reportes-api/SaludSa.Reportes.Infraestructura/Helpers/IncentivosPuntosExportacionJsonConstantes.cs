namespace Reportes.Infraestructura.Helpers;

/// <summary>
/// Nombres de propiedades JSON y textos compartidos entre exportación de detalle y resumen de incentivos por puntos.
/// </summary>
internal static class IncentivosPuntosExportacionJsonConstantes
{
    internal const string MensajeJsonSinArreglo = "La respuesta de Ventas no contiene un arreglo JSON en 'datos'.";

    internal static class CatalogoTiposParametro
    {
        internal const string GrupoProducto = "INTERNACIONAL_CATALOGO_GRUPO_PRODUCTO";
        internal const string ExclusionGrupoProducto3 = "INTERNACIONAL_GRUPO3_EXCLUIR_AGRUPACION_POR_PLAN";
    }

    internal static class TitulosSeccionExportacion
    {
        internal const string VentasGerente = "VENTAS GERENTE";
        internal const string VentasAgencia = "VENTAS AGENCIA";
    }

    internal static class PropiedadesRaizYCatalogo
    {
        internal const string Datos = "datos";
        internal const string DetallePorPlan = "detallePorPlan";
        internal const string DetallePorPlanVentasLugaresGerencia = "detallePorPlanVentasLugaresGerencia";
        /// <summary>Clave JSON en el detalle por persona (payload Ventas).</summary>
        internal const string ClaveJsonReferenciasCatalogo = "referenciasCatalogoInternacional";
        internal const string CalculoExtra = "calculoExtra";
        internal const string CalculoExtraSnake = "calculo_extra";
        internal const string Multiplicador = "multiplicador";
        internal const string TipoParametro = "tipoParametro";
        internal const string TipoParametroSnake = "tipo_parametro";
        internal const string Id = "id";
        internal const string Nombre = "nombre";
    }

    internal static class VendedorYListado
    {
        internal static readonly string[] IdVendedor = ["idVendedor", "id_vendedor"];
        internal static readonly string[] Identificacion = [
            "identificacionVendedor",
            "identificacion_vendedor",
            "numeroIdentificacion",
            "numero_identificacion"];
        internal static readonly string[] NombreCompleto = [
            "nombreVendedor",
            "nombre_vendedor",
            "nombreCompleto",
            "nombre_completo"];
        internal static readonly string[] NombrePerfil = [
            "nombrePerfil",
            "nombre_perfil",
            "perfilNombre",
            "perfil_nombre"];
        internal static readonly string[] CodigoAgente = [
            "usuario",
            "codigoAgente",
            "codigo_agente",
            "codigoUsuario",
            "codigo_usuario"];
        internal static readonly string[] Agencia = [
            "nombresLugaresConcatenados",
            "nombres_lugares_concatenados",
            "agenciaNombre",
            "agencia_nombre"];
    }

    internal static class ResumenPorMes
    {
        internal const string Anio = "anio";
        internal const string Mes = "mes";
        internal static readonly string[] Comision = ["Comision", "comision"];
    }

    internal static class CumplimientoDigitalizacion
    {
        internal const string TextoCumple = "Cumple";
        internal const string TextoNoCumple = "No cumple";
        internal static readonly string[] PropiedadesBooleanasCumple =
        [
            "cumple",
            "cumpleEstandarDigitalizados",
            "cumple_estandar_digitalizados"
        ];
        internal static readonly string[] PropiedadesTextoCumplimiento =
        [
            "cumplimientoEstandarDigitalizados",
            "cumplimiento_estandar_digitalizados",
            "cumplimientoAgenciaDigitalizados",
            "cumplimiento_agencia_digitalizados",
            "cumple",
            "cumpleEstandarDigitalizados",
            "cumple_estandar_digitalizados"
        ];
    }

    internal static class IncentivosMonetarios
    {
        internal const string Comision = "comision";
        internal const string Commission = "commission";
        internal static readonly string[] PropiedadesDetalleOListado =
        [
            "incentivosMonetarios",
            "incentivos_monetarios",
            "incentivosMonetariosDigitalizados",
            "incentivos_monetarios_digitalizados",
            Comision,
            Commission
        ];
    }

    internal static class PlanYMetricas
    {
        internal static readonly string[] EsAgregacionPorGrupoProducto =
            ["esAgregacionPorGrupoProducto", "es_agregacion_por_grupo_producto"];
        internal static readonly string[] PuntosGanadosVentas = ["puntosGanadosVentas", "puntos_ganados_ventas"];
        internal static readonly string[] VentasCobradasDigitalizadas =
            ["ventasCobradasDigitalizadas", "ventas_cobradas_digitalizadas"];
        internal static readonly string[] PuntosGanadosUpgrades = ["puntosGanadosUpgrades", "puntos_ganados_upgrades"];
        internal static readonly string[] UpgradesCobradasDigitalizadas =
            ["upgradesCobradasDigitalizadas", "upgrades_cobradas_digitalizadas"];
        internal static readonly string[] VentasMesActualCobradas =
            ["ventasMesActualCobradas", "ventas_mes_actual_cobradas"];
        internal static readonly string[] VentasMesesAnterioresCobradas =
            ["ventasMesesAnterioresCobradas", "ventas_meses_anteriores_cobradas"];
        internal static readonly string[] UpgradesMesActualCobradas =
            ["upgradesMesActualCobradas", "upgrades_mes_actual_cobradas"];
        internal static readonly string[] UpgradesMesesAnterioresCobradas =
            ["upgradesMesesAnterioresCobradas", "upgrades_meses_anteriores_cobradas"];
        internal static readonly string[] PuntosGanadosPlan = ["puntosGanadosPlan", "puntos_ganados_plan"];
        internal const string IdProducto = "idProducto";
        internal const string IdGrupoProducto = "idGrupoProducto";
    }
}
