namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para consultar listado de clientes
/// </summary>
public record ConsultarClientesListadoRequest
{
    /// <summary>
    /// Número de página (opcional, si se proporciona junto con TamanoPagina se usa paginación)
    /// </summary>
    public int? Pagina { get; init; }

    /// <summary>
    /// Tamaño de página (opcional, si se proporciona junto con Pagina se usa paginación)
    /// </summary>
    public int? TamanoPagina { get; init; }

    /// <summary>
    /// ID del sponsor para filtrar clientes (opcional)
    /// </summary>
    public Guid? IdSponsor { get; init; }

    /// <summary>
    /// Búsqueda por texto: nombre, identificación, ubicación del interviniente
    /// y también por número de certificado (Ventas.Documentos.NumeroCertificado). (opcional)
    /// </summary>
    public string? Busqueda { get; init; }
}
