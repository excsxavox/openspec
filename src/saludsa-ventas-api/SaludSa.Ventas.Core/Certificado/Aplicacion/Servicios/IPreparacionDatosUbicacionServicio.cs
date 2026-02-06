namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para preparar datos de ubicación
/// </summary>
public interface IPreparacionDatosUbicacionServicio
{
    /// <summary>
    /// Prepara los datos de ubicación (códigos de provincia y ciudad)
    /// </summary>
    Task<(string codigoProvincia, string codigoCiudad)> PrepararDatosUbicacionAsync(
        Guid? idProvincia,
        Guid? idCiudad,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los IDs de Affinity desde un inmueble
    /// </summary>
    Task<(int provinciaIdAffinity, int ciudadIdAffinity)> ObtenerIdsAffinityDesdeInmuebleAsync(
        Guid? idProvincia,
        Guid? idCiudad,
        CancellationToken cancellationToken = default);
}
