namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Define una hoja dentro de la plantilla de cabecera solicitada a Reportes.
/// </summary>
/// <param name="NombreHoja">Nombre de la pestaña.</param>
/// <param name="TituloReporte">Título en la cabecera corporativa.</param>
/// <param name="NumeroColumnasAnchoCuerpo">Columnas de ancho del cuerpo (fusiones de cabecera).</param>
public sealed record PlantillaCabeceraExcelHojaDefinicion(
    string NombreHoja,
    string TituloReporte,
    int NumeroColumnasAnchoCuerpo);

/// <summary>
/// Fila y columna (1-based) donde debe comenzar el bloque de tabla del reporte en una hoja.
/// </summary>
/// <param name="NombreHoja">Nombre de la pestaña.</param>
/// <param name="FilaInicioContenido">Fila del primer encabezado de columna de datos.</param>
/// <param name="ColumnaInicioContenido">Columna inicial del cuerpo.</param>
public sealed record PlantillaCabeceraExcelPosicionHoja(
    string NombreHoja,
    int FilaInicioContenido,
    int ColumnaInicioContenido);

/// <summary>
/// Resultado de la plantilla generada por Reportes.
/// </summary>
/// <param name="LibroExcel">Archivo <c>.xlsx</c> con cabeceras y hojas vacías debajo del bloque corporativo.</param>
/// <param name="Posiciones">Posiciones por hoja (mismo orden que la solicitud).</param>
public sealed record PlantillaCabeceraExcelReportesResultado(
    byte[] LibroExcel,
    IReadOnlyList<PlantillaCabeceraExcelPosicionHoja> Posiciones);

/// <summary>
/// Contexto de fechas y sponsor para solicitar la cabecera corporativa al exportar el flujo ejecutivo.
/// </summary>
/// <param name="FechaDesde">Fecha inicial del filtro (opcional).</param>
/// <param name="FechaHasta">Fecha final del filtro (opcional).</param>
/// <param name="SponsorId">Id del sponsor (típicamente <c>IdTenant</c> o compañía).</param>
public sealed record ExportacionFlujoEjecutivoCabeceraReportesContextoDto(
    DateTime? FechaDesde,
    DateTime? FechaHasta,
    string? SponsorId);
