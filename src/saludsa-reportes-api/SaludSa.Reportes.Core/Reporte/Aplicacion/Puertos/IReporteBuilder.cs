using Reportes.Aplicacion.DTOs;

namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Builder para construir documentos de reporte (patrón Builder)
/// Permite construir documentos de forma flexible y extensible
/// </summary>
public interface IReporteBuilder
{
    /// <summary>
    /// Agrega el encabezado del reporte con título y rango de fechas
    /// </summary>
    /// <param name="titulo">Título del reporte</param>
    /// <param name="fechaDesde">Fecha desde (opcional)</param>
    /// <param name="fechaHasta">Fecha hasta (opcional)</param>
    void AddHeader(string titulo, DateTime? fechaDesde = null, DateTime? fechaHasta = null);

    /// <summary>
    /// Agrega el logo del reporte
    /// </summary>
    /// <param name="logo">Logo en bytes (opcional)</param>
    void AddLogo(byte[]? logo);

    /// <summary>
    /// Agrega el nombre del sponsor en la cabecera del reporte (ej. cuando se envía idcompania/sponsorId).
    /// </summary>
    /// <param name="nombreSponsor">Nombre del sponsor a mostrar en el Excel.</param>
    void AddSponsorNombre(string? nombreSponsor);

    /// <summary>
    /// Agrega la tabla con los datos del reporte
    /// </summary>
    /// <typeparam name="T">Tipo de los items de datos</typeparam>
    /// <param name="data">Lista de datos a incluir en la tabla</param>
    /// <param name="columnMappings">Mapeo personalizado de nombres de columnas (opcional)</param>
    void AddTable<T>(List<T> data, Dictionary<string, string>? columnMappings = null);

    /// <summary>
    /// Agrega los filtros aplicados al reporte
    /// </summary>
    /// <param name="filtros">Diccionario con los filtros aplicados (nombre del filtro, valor)</param>
    void AddFiltros(Dictionary<string, string> filtros);

    /// <summary>
    /// Establece los filtros de grupo de productos, productos, plan y zonificación para mostrar en la fila 5 del reporte.
    /// Respeta la jerarquía: si grupoProductos es "Todos", no se mostrarán productos ni plan.
    /// Los filtros de zonificación muestran el nombre real del filtro (Agencia, Región, Zona, etc.). Si la lista está vacía, no se muestra nada.
    /// </summary>
    /// <param name="grupoProductos">Valor del filtro de grupo de productos (si es null o vacío, se mostrará "Todos")</param>
    /// <param name="productos">Valor del filtro de productos (si es null o vacío o si grupoProductos es "Todos", se mostrará "Todos")</param>
    /// <param name="plan">Valor del filtro de plan (si es null o vacío o si grupoProductos es "Todos", se mostrará "Todos")</param>
    /// <param name="filtrosZonificacion">Lista de (Etiqueta, Valor) para zonificación (ej. Agencia: 204). Si vacía, no se muestra fila de zonificación.</param>
    void SetFiltrosProductosYZonificacion(string? grupoProductos, string? productos, string? plan, IReadOnlyList<(string Etiqueta, string Valor)>? filtrosZonificacion);

    /// <summary>
    /// Agrega un mensaje cuando no hay datos
    /// </summary>
    /// <param name="mensaje">Texto que se muestra en lugar de la tabla</param>
    void AddMensajeSinDatos(string mensaje);

    /// <summary>
    /// Agrega la sección de totales del Reporte de Detalle de Pagos después de los filtros y antes de la tabla de detalle.
    /// </summary>
    /// <param name="totales">DTO con los totales agregados del reporte</param>
    void AddTotalesDetallePagos(Reportes.Aplicacion.DTOs.ReporteDetallePagosTotalesAgregadosDto totales);

    /// <summary>
    /// Activa el layout de encabezado específico para Detalle de Pagos Grupales (logos a los lados, sponsor centrado sin solaparse).
    /// Debe llamarse antes de <see cref="AddHeader"/> en la exportación de ese reporte.
    /// </summary>
    void ActivarEncabezadoDetallePagosGrupales();

    /// <summary>
    /// Solo para exportación Excel de Detalle de Pagos Grupales: renombra la hoja principal a "Resumen de pagos"
    /// y crea la hoja "Detalle de pagos" (rellenar con <see cref="AgregarTablaDetallePagosGrupalesSegundaHoja"/> tras la tabla del resumen).
    /// </summary>
    void ConfigurarExportacionDetallePagosGrupalesDosHojas();

    /// <summary>
    /// Escribe la tabla de detalle por titular en la segunda hoja del Excel de Detalle de Pagos Grupales.
    /// Requiere haber llamado antes a <see cref="ConfigurarExportacionDetallePagosGrupalesDosHojas"/>.
    /// </summary>
    /// <param name="data">Filas al detalle (mismos criterios que el resumen).</param>
    /// <param name="columnMappings">Mapeo opcional de nombres de columnas.</param>
    void AgregarTablaDetallePagosGrupalesSegundaHoja(
        List<ReporteDetallePagosGrupalesDetalleFilaDto> data,
        Dictionary<string, string>? columnMappings = null);

    /// <summary>
    /// Construye y retorna el documento final
    /// </summary>
    /// <returns>Documento en bytes</returns>
    byte[] Build();
}


