using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Puerto de salida para obtener la parametrización de un incentivo desde la base de datos.
/// </summary>
public interface IParametrizacionIncentivoRepositorio
{
    /// <summary>
    /// Obtiene la parametrización del incentivo por código y opcionalmente por compañía.
    /// </summary>
    /// <param name="codigo">Código del incentivo</param>
    /// <param name="idCompania">Identificador de compañía (null para ignorar filtro)</param>
    /// <param name="fechaVigencia">Fecha para filtrar parámetros vigentes</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Parametrización o null si no existe</returns>
    Task<ParametrizacionIncentivoDto?> ObtenerPorCodigoAsync(
        string codigo,
        Guid? idCompania,
        DateOnly fechaVigencia,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los parámetros vigentes del incentivo por código sin exigir API ni regla (solo <c>Incentivo</c> + <c>IncentivoParametros</c>).
    /// </summary>
    /// <param name="codigo">Código del incentivo.</param>
    /// <param name="idCompania">Identificador de compañía (null para ignorar filtro).</param>
    /// <param name="fechaVigencia">Fecha para filtrar parámetros vigentes.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista vacía si el incentivo no existe; en caso contrario los parámetros vigentes.</returns>
    Task<List<ParametroIncentivoDto>> ObtenerParametrosPorCodigoIncentivoAsync(
        string codigo,
        Guid? idCompania,
        DateOnly fechaVigencia,
        CancellationToken cancellationToken = default);
}
