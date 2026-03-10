namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para consultar información completa del cliente
/// </summary>
public record ConsultarInfoClienteRequest
{
    /// <summary>
    /// Número de identificación del cliente (opcional, si se proporciona solo retorna ese cliente)
    /// </summary>
    public string? NumeroIdentificacion { get; init; }

    /// <summary>
    /// ID del cliente (opcional, alternativa a NumeroIdentificacion)
    /// </summary>
    public Guid? IdCliente { get; init; }

    /// <summary>
    /// Incluir opciones de selects (catálogos) en la respuesta (default: true)
    /// </summary>
    public bool IncluirOpcionesSelects { get; init; } = true;

    /// <summary>
    /// ID de sponsor opcional para filtrar. Si no se envía, el caso de uso usa el IdCompania del usuario (token).
    /// </summary>
    public Guid? IdSponsor { get; init; }

    /// <summary>
    /// ID de la venta (opcional). Si se envía, la información del producto, contratante y facturación se resuelve para esa venta.
    /// Si no se envía, se usa la primera venta en estado COMPLETADO del cliente.
    /// </summary>
    public Guid? IdVenta { get; init; }

    /// <summary>
    /// Rol del cliente en la ficha: "Titular" o "Contratante". Cuando titular y contratante son la misma persona se usa "titular".
    /// Cuando son distintos, indica si los datos de contacto mostrados corresponden al titular o al contratante.
    /// </summary>
    public string? Rol { get; init; }
}

/// <summary>
/// Item devuelto por consulta por cédula: IdCliente e información del cliente (para que el controlador enriquezca con sponsors y ficha venta).
/// </summary>
/// <param name="IdCliente">ID del cliente.</param>
/// <param name="Info">Información base del cliente (datos generales, contactos, direcciones, opciones selects).</param>
public record ConsultarInfoClientePorCedulaItem(Guid IdCliente, ConsultarInfoClienteResponse Info);

/// <summary>
/// Respuesta del endpoint info: lista de ítems con IdCliente e información del cliente (para que el front agrupe por sponsor).
/// Los catálogos (opcionesSelects) van una sola vez en la raíz, no repetidos en cada ítem.
/// </summary>
/// <param name="Resultados">Lista de (IdCliente, Info), una por cada cliente solicitado o encontrado por cédula.</param>
/// <param name="OpcionesSelects">Catálogos para formularios (provincias, ciudades, géneros, etc.), una sola vez para toda la respuesta.</param>
public record ConsultarInfoClientePorCedulaResponse(
    List<ConsultarInfoClientePorCedulaItem> Resultados,
    OpcionesSelectsDto? OpcionesSelects = null);
