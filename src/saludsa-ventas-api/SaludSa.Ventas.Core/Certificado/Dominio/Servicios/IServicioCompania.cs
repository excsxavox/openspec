using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para obtener información de compañía mediante gRPC
/// </summary>
public interface IServicioCompania
{
    /// <summary>
    /// Obtiene el nombre de la compañía por IdTenant (IdCompania) mediante gRPC
    /// </summary>
    /// <param name="idTenant">IdCompania/IdTenant de la compañía</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado con el nombre de la compañía o un mensaje de error si falla</returns>
    Task<Resultado<string?>> ObtenerNombreCompaniaAsync(
        Guid idTenant,
        CancellationToken cancellationToken = default);
}
