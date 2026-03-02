namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

/// <summary>
/// Request del endpoint ficha cliente call center.
/// Solo se recibe idCliente; con él se busca IdAffinity en base de datos para llamar a los servicios externos (client_id).
/// </summary>
public record FichaClienteCallCenterRequest(Guid IdCliente);

/// <summary>
/// Un ítem de la respuesta: tipo de consulta externa y datos devueltos por esa API.
/// Data sigue una estructura definida en contratos: <see cref="FichaClienteCallCenterDatosConLista"/> (incidentes, cancelaciones, control-calidad, citas),
/// <see cref="FichaClienteCallCenterDatosConContenido"/> (welcome-campaign, complaint) o <see cref="ServiciosAsistenciaClienteResponse"/> (servicio-cliente).
/// </summary>
public record FichaClienteCallCenterItem(string Tipo, object? Data);

/// <summary>
/// Respuesta del endpoint: código Affinity del cliente y lista de resultados, uno por cada API externa llamada (incidentes, cancelaciones, control-calidad, citas, servicio-cliente).
/// </summary>
/// <param name="Items">Lista de ítems por tipo de gestión.</param>
/// <param name="CodigoAffinity">Código Affinity del cliente (obtenido desde BD a partir de idCliente); null si el cliente no tiene IdAffinity.</param>
public record FichaClienteCallCenterRespuesta(List<FichaClienteCallCenterItem> Items, string? CodigoAffinity = null);
