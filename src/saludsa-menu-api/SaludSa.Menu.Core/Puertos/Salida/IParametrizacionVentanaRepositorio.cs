using SaludSa.Compartido.Dominio.ConfiguracionVenta;

namespace SaludSa.Menu.Core.Puertos.Salida;

/// <summary>
/// Puerto de salida para consultar parametrizaciones de ventana (configuración por componente y compañía).
/// </summary>
public interface IParametrizacionVentanaRepositorio
{
    /// <summary>
    /// Obtiene la parametrización activa por componente, compañía y código de configuración.
    /// </summary>
    /// <param name="idComponenteUI">Id del componente UI.</param>
    /// <param name="idCompania">Id de la compañía (tenant).</param>
    /// <param name="codigoConfiguracion">Código de la configuración (ej: consultar-cliente-config).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>La parametrización encontrada o null si no existe o no está activa.</returns>
    Task<ParametrizacionVentana?> ObtenerPorComponenteCompaniaCodigoAsync(
        Guid idComponenteUI,
        Guid idCompania,
        string codigoConfiguracion,
        CancellationToken cancellationToken = default);
}
