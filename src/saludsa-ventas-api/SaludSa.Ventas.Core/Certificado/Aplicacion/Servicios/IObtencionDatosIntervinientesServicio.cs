namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para obtener datos de intervinientes (dirección, email, teléfono, ciudad) a partir de un cliente
/// </summary>
public interface IObtencionDatosIntervinientesServicio
{
    /// <summary>
    /// Obtiene dirección y email del interviniente asociado a un cliente
    /// </summary>
    /// <param name="idCliente">Identificador del cliente</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con dirección y email del interviniente</returns>
    Task<(string? Direccion, string? Email)> ObtenerDatosIntervinientePorClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken);

    /// <summary>
    /// Obtiene datos de contacto (email, teléfono, ciudad) del interviniente asociado a un cliente
    /// </summary>
    /// <param name="idCliente">Identificador del cliente</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con email, teléfono y ciudad del interviniente</returns>
    Task<(string? Email, string? Telefono, string? Ciudad)> ObtenerDatosContactoIntervinientePorClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken);
}
