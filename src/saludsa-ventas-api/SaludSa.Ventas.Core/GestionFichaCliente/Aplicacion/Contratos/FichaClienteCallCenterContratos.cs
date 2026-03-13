namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

/// <summary>
/// Request del endpoint ficha cliente call center.
/// Se recibe la cédula (número de identificación) del interviniente; se buscan todos los intervinientes con esa cédula,
/// y por cada uno se obtiene el IdAffinity del cliente para llamar a los servicios externos (una llamada por cada cliente).
/// Cuando IdSponsor tiene valor (usuario sponsor con compañía), la respuesta se filtra por companyId = idAffinity de esa compañía (tabla companiaNegocio).
/// </summary>
/// <param name="NumeroIdentificacion">Número de identificación (cédula) del interviniente.</param>
/// <param name="IdSponsor">GUID de la compañía (sponsor) para filtrar por su idAffinity (companyId). Opcional.</param>
public record FichaClienteCallCenterRequest(string NumeroIdentificacion, Guid? IdSponsor = null);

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

/// <summary>
/// Respuesta del endpoint cuando se consulta por cédula: una ficha por cada cliente (IdAffinity) que tenga un interviniente con esa cédula.
/// Si hay 5 intervinientes con esa cédula se realizan 5 llamadas al external y se devuelven 5 fichas.
/// </summary>
/// <param name="Resultados">Lista de fichas, una por cada cliente encontrado con la cédula indicada.</param>
public record FichaClienteCallCenterRespuestaPorCedula(List<FichaClienteCallCenterRespuesta> Resultados);
