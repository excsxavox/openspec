namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para consultar la contraparte (contratante o titulares) según el rol del cliente en las ventas.
/// </summary>
public record ConsultarContrapartesFichaRequest
{
    /// <summary>
    /// ID del cliente (titular o contratante según <see cref="Rol"/>).
    /// </summary>
    public Guid IdCliente { get; init; }

    /// <summary>
    /// Rol del cliente: "titular", "contratante" o ambos separados por coma (p. ej. "titular,contratante").
    /// Si es titular, se devuelve la info del contratante de esa(s) venta(s).
    /// Si es contratante, se devuelve la lista de titulares de las ventas asignadas.
    /// Si se solicitan ambos, la respuesta incluye <c>Contratante</c> y <c>Titulares</c> en una sola consulta.
    /// </summary>
    public string Rol { get; init; } = string.Empty;

    /// <summary>
    /// ID de venta opcional. Cuando el rol es titular, si se envía se usa esta venta para obtener el contratante.
    /// </summary>
    public Guid? IdVenta { get; init; }
}
