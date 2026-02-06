using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.DbContext;
using SaludSa.Ventas.Infraestructura.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Factory para crear instancias de repositorios para paralelización
/// </summary>
public class RepositorioFactory : IRepositorioFactory
{
    private readonly IDbContextFactory<VentasDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    public RepositorioFactory(
        IDbContextFactory<VentasDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<IIntervinienteRepositorio> CrearIntervinienteRepositorioAsync(CancellationToken cancellationToken = default)
    {
        var contexto = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        return new IntervinienteRepositorio(contexto, _loggerEventGrid);
    }

    public async Task<IClienteRepositorio> CrearClienteRepositorioAsync(CancellationToken cancellationToken = default)
    {
        var contexto = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        return new ClienteRepositorio(contexto, _loggerEventGrid);
    }
}
