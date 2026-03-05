using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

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

    /// <summary>
    /// Obtiene el contexto del sponsor (LogoUrl y nombre) por idAffinity o idCompania para el header de Ventas.
    /// </summary>
    /// <param name="idAffinity">IdAffinity del sponsor (prioridad si tiene valor).</param>
    /// <param name="idCompania">IdCompania/IdTenant (se usa si idAffinity no se proporciona).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Resultado con LogoUrl y NombreSponsor desde la tabla Companias; fallo si no se proporciona ningún identificador.</returns>
    Task<Resultado<ContextoSponsorDto>> ObtenerContextoSponsorAsync(
        int? idAffinity,
        Guid? idCompania,
        CancellationToken cancellationToken = default);
}
