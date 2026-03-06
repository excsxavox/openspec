namespace SaludSa.Menu.Core.Puertos.Entrada;

/// <summary>
/// Puerto de entrada para obtener la URL de configuración (JSON en Blob) de una parametrización de ventana.
/// </summary>
public interface IObtenerParametrizacionVentanaServicio
{
    /// <summary>
    /// Obtiene la URL del JSON de configuración para el componente, compañía y código dados.
    /// </summary>
    /// <param name="idComponenteUI">Id del componente UI.</param>
    /// <param name="idCompania">Id de la compañía (tenant).</param>
    /// <param name="codigoConfiguracion">Código de la configuración (ej: consultar-cliente-config).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>URL del JSON si existe parametrización activa; null en caso contrario.</returns>
    Task<string?> ObtenerUrlJsonAsync(
        Guid idComponenteUI,
        Guid idCompania,
        string codigoConfiguracion,
        CancellationToken cancellationToken = default);
}
