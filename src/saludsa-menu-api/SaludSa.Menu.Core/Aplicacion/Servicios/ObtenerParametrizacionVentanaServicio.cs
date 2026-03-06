using SaludSa.Menu.Core.Puertos.Entrada;
using SaludSa.Menu.Core.Puertos.Salida;

namespace SaludSa.Menu.Core.Aplicacion.Servicios;

/// <summary>
/// Servicio de aplicación para obtener la URL de configuración de una parametrización de ventana.
/// </summary>
public class ObtenerParametrizacionVentanaServicio : IObtenerParametrizacionVentanaServicio
{
    private readonly IParametrizacionVentanaRepositorio _repositorio;

    /// <summary>
    /// Inicializa el servicio con el repositorio de parametrizaciones.
    /// </summary>
    /// <param name="repositorio">Repositorio de parametrizaciones de ventana.</param>
    public ObtenerParametrizacionVentanaServicio(IParametrizacionVentanaRepositorio repositorio)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
    }

    /// <inheritdoc />
    public async Task<string?> ObtenerUrlJsonAsync(
        Guid idComponenteUI,
        Guid idCompania,
        string codigoConfiguracion,
        CancellationToken cancellationToken = default)
    {
        // Primero intentar por compañía del usuario (registros con IdCompania = usuario = validación por compañía).
        var parametrizacion = await _repositorio.ObtenerPorComponenteCompaniaCodigoAsync(
            idComponenteUI,
            idCompania,
            codigoConfiguracion,
            cancellationToken).ConfigureAwait(false);

        // Si no hay registro para esa compañía y el usuario tiene compañía, fallback a global (IdCompania vacío = "para todos").
        if (parametrizacion == null && idCompania != Guid.Empty)
        {
            parametrizacion = await _repositorio.ObtenerPorComponenteCompaniaCodigoAsync(
                idComponenteUI,
                Guid.Empty,
                codigoConfiguracion,
                cancellationToken).ConfigureAwait(false);
        }

        return parametrizacion?.UrlJson;
    }
}
