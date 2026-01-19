using SaludSa.Digitalizacion.Core.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Core.Dominio.Entidades;

namespace SaludSa.Digitalizacion.Core.Puertos.Salida;

/// <summary>
/// Puerto de salida para operaciones de repositorio de registros de digitalización
/// </summary>
public interface IRegistroDigitalizacionRepositorio
{
    /// <summary>
    /// Busca registros con filtros y paginación
    /// </summary>
    Task<(List<RegistroDigitalizacion> registros, int total)> BuscarAsync(
        BuscarRegistrosSolicitud solicitud,
        Guid? idSponsorFiltro,
        Guid? idAgenciaFiltro,
        Guid? idRegionFiltro,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un registro por su ID
    /// </summary>
    Task<RegistroDigitalizacion?> ObtenerPorIdAsync(
        Guid idRegistro,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea un nuevo registro
    /// </summary>
    Task<RegistroDigitalizacion> CrearAsync(
        RegistroDigitalizacion registro,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza un registro existente
    /// </summary>
    Task ActualizarAsync(
        RegistroDigitalizacion registro,
        CancellationToken cancellationToken = default);
}
