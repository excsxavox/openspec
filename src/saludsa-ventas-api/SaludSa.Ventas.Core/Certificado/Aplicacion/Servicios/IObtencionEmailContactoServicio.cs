namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para obtener email desde contactos de un cliente
/// </summary>
public interface IObtencionEmailContactoServicio
{
    /// <summary>
    /// Obtiene el primer email activo desde los contactos de un cliente
    /// </summary>
    Task<string?> ObtenerEmailDesdeContactosAsync(
        Guid idCliente,
        CancellationToken cancellationToken = default);
}
