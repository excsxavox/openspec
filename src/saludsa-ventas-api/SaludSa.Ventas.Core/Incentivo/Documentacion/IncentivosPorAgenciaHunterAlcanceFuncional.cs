namespace SaludSa.Ventas.Core.Incentivo.Documentacion;

/// <summary>
/// Requerimiento de producto para el flujo de incentivos Hunter (clientes con IdAffinity distinto de 9).
/// Documentación de dominio en código; la implementación técnica debe cubrir estos ítems sin contradecirlos.
/// </summary>
/// <remarks>
/// <para><b>1. Modelo de datos de zonificación Hunter.</b> Crear o ajustar estructura jerárquica: País, Ciudad, Departamento. Permitir futuras nuevas zonificaciones sin romper histórico.</para>
/// <para><b>2. Carga masiva del archivo enviado por Hunter.</b> Proceso para importar archivo con número de ejecutivos/jefaturas por departamento. Validar estructura del archivo. Registrar errores de carga. Permitir actualizaciones posteriores por cambios de Hunter.</para>
/// <para><b>3. Gestión de usuarios Hunter.</b> Usuarios tipo: Ejecutivo, Ejecutivo sin presupuesto, Jefatura. Asociar cada usuario a departamento. Activar/inactivar usuarios según cambios manuales de Hunter. Guardar histórico de movimientos.</para>
/// <para><b>4. Integración con tablas históricas.</b> Usar o mapear: SAD_USUARIO_HISTORICO_HUNTER, ASB_PRM_COMISION_HUNTER, ASB_PRM_COMISION_JEFATURA_HUNTER. Garantizar consulta histórica por período.</para>
/// <para><b>5. Motor de cálculo de incentivos para ejecutivos.</b> Reglas: 0 a 4 ventas sin comisión; 5 a 9 ventas: 2 USD individual / 3 USD familiar; 10 o más: 5 USD individual / 7 USD familiar. Diferenciar ventas de plan individual vs familiar. Reglas parametrizables por período (pueden cambiar).</para>
/// <para><b>6. Motor de cálculo de incentivos para jefatura.</b> Presupuesto por departamento según número de vendedores asignados. Excluir usuarios sin presupuesto del cálculo de presupuesto. Base: número de asesores al último día del rango consultado. Comisión jefatura: 0% a 49.99% del presupuesto sin comisión; 50% a 99.99%: 1 USD por plan del equipo; 100% o más: 2 USD por plan del equipo. En reporte de jefaturas solo el último jefe registrado en la oficina.</para>
/// <para><b>7. Cálculo del número de vendedores por jefe/departamento.</b> Cuántos vendedores tiene cada jefatura. Excluir ejecutivos sin presupuesto donde aplique. Histórico por período para no mezclar estructuras actuales con períodos pasados.</para>
/// <para><b>8. Servicio de consulta del reporte.</b> Endpoint reporte por Ejecutivo. Endpoint reporte por Jefatura. Filtros: Sponsor, Período/rango, Ciudad, Departamento, Ejecutivo/Jefe. Retornar dataset listo para tabla.</para>
/// <para><b>9. Catálogos para filtros.</b> Endpoint ciudades. Endpoint departamentos por ciudad. Endpoint ejecutivos por departamento. Endpoint jefes por departamento/período. Incluir opción «Todos».</para>
/// <para><b>10. Persistencia e histórico de parámetros.</b> Guardar metas/comisiones por período para asesores y jefaturas. Histórico para recalcular consultas viejas correctamente. Evitar que un cambio de reglas afecte períodos cerrados.</para>
/// <para><b>11. Proceso al registrar ventas.</b> Identificar origen del registro de ventas. Enlazar venta con: ejecutivo, ciudad, departamento, tipo de plan, período. Dejar la venta disponible para cálculo del reporte de incentivos.</para>
/// <para><b>12. Validaciones de negocio.</b> Existencia de configuración de comisiones para el período. Usuario pertenece a zonificación válida. Consistencia entre histórico de usuarios y ventas.</para>
/// </remarks>
public static class IncentivosPorAgenciaHunterAlcanceFuncional
{
    /// <summary>
    /// Clave lógica del documento de alcance (referencia estable desde otras piezas del código o trazabilidad).
    /// </summary>
    public const string ClaveAlcanceDocumentado = nameof(IncentivosPorAgenciaHunterAlcanceFuncional);
}
