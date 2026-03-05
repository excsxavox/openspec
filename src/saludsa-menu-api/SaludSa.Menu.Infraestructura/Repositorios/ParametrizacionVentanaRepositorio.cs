using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Dominio.ConfiguracionVenta;
using SaludSa.Menu.Core.Puertos.Salida;
using SaludSa.Menu.Infraestructura.Persistencia;

namespace SaludSa.Menu.Infraestructura.Repositorios;

/// <summary>
/// Repositorio para consultar parametrizaciones de ventana desde la base de datos del Menú.
/// </summary>
public class ParametrizacionVentanaRepositorio : IParametrizacionVentanaRepositorio
{
    private readonly MenuContextoDb _contexto;

    /// <summary>
    /// Inicializa el repositorio con el contexto de base de datos.
    /// </summary>
    /// <param name="contexto">Contexto de base de datos del Menú.</param>
    public ParametrizacionVentanaRepositorio(MenuContextoDb contexto)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
    }

    /// <inheritdoc />
    public async Task<ParametrizacionVentana?> ObtenerPorComponenteCompaniaCodigoAsync(
        Guid idComponenteUI,
        Guid idCompania,
        string codigoConfiguracion,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.ParametrizacionesVentana
            .Where(p => p.IdComponenteUI == idComponenteUI
                && p.IdCompania == idCompania
                && p.CodigoConfiguracion == codigoConfiguracion
                && p.Activo
                && p.FechaEliminacion == null)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
