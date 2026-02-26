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
}
