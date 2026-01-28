namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para obtener datos de plan
/// </summary>
public interface IObtencionDatosPlanServicio
{
    /// <summary>
    /// Obtiene el nombre del plan desde el servicio de catálogos
    /// </summary>
    Task<string?> ObtenerNombrePlanAsync(int idPlan, int? idEmpresa, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el tipo de plan (persona/bienes) y el nombre del plan desde el catálogo planes-con-precios
    /// </summary>
    Task<(bool esPersona, string? nombrePlan)> ObtenerTipoPlanYNombreDesdeCatalogoAsync(
        long idSponsor,
        int idGrupoProducto,
        int idPlan,
        Guid idVentas,
        CancellationToken cancellationToken = default);
}
