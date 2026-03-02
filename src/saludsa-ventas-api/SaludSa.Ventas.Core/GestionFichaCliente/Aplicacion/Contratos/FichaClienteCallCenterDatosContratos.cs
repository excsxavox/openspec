namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

/// <summary>
/// Estructura de datos cuando la API externa devuelve una lista (incidentes, cancelaciones, control-calidad, citas).
/// Define la forma estándar que recibe el consumidor del endpoint ficha cliente call center.
/// </summary>
/// <param name="Exito">Indica si la llamada al servicio externo fue exitosa.</param>
/// <param name="Mensaje">Mensaje devuelto por el servicio (o de error).</param>
/// <param name="Datos">Lista de elementos (incidentes, cancelaciones, registros de control de calidad, citas). Puede ser null en error.</param>
public record FichaClienteCallCenterDatosConLista(bool Exito, string Mensaje, object? Datos);

/// <summary>
/// Estructura de datos cuando la API externa devuelve contenido en texto (welcome-campaign, complaint).
/// Define la forma estándar que recibe el consumidor del endpoint ficha cliente call center.
/// </summary>
/// <param name="Exito">Indica si la llamada al servicio externo fue exitosa.</param>
/// <param name="Mensaje">Mensaje devuelto por el servicio (o de error).</param>
/// <param name="Contenido">Contenido en texto (JSON o HTML según el servicio).</param>
public record FichaClienteCallCenterDatosConContenido(bool Exito, string Mensaje, string Contenido);
