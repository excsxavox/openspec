using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;
using SaludSa.IncentivoFunction.Infrastructure.DbContext;
using SaludSa.IncentivoFunction.Infrastructure.Entidades;

namespace SaludSa.IncentivoFunction.Infrastructure.Adaptadores;

/// <summary>
/// Adaptador de salida que consulta incentivos desde la base de datos (bdd-ventas-nexsa-dev)
/// usando EF Core y la cadena de conexión obtenida desde Azure Key Vault.
/// </summary>
public class IncentivoAdaptador : IIncentivoPort
{
    private readonly IServicioKeyVault _servicioKeyVault;
    private readonly string _nombreSecreto;
    private readonly ILoggerPort _loggerPort;

    public IncentivoAdaptador(
        IServicioKeyVault servicioKeyVault,
        string nombreSecreto,
        ILoggerPort loggerPort)
    {
        _servicioKeyVault = servicioKeyVault ?? throw new ArgumentNullException(nameof(servicioKeyVault));
        _nombreSecreto = nombreSecreto ?? throw new ArgumentNullException(nameof(nombreSecreto));
        _loggerPort = loggerPort ?? throw new ArgumentNullException(nameof(loggerPort));
    }

    public async Task<IEnumerable<IncentivoInfo>> ObtenerIncentivosActivosAsync(
        int idCompania,
        CancellationToken cancellationToken = default)
    {
        var cadenaConexion = await _servicioKeyVault.ObtenerSecretoAsync(_nombreSecreto);
        var opciones = new DbContextOptionsBuilder<IncentivoConsultaDbContext>()
            .UseSqlServer(cadenaConexion)
            .Options;

        await using var context = new IncentivoConsultaDbContext(opciones);

        var lista = await context.Incentivos
            .AsNoTracking()
            .Where(i => i.Activo && i.IdCompania == idCompania)
            .OrderBy(i => i.Codigo)
            .Select(i => new IncentivoInfo
            {
                Id = i.Id,
                IdTipoIncentivo = i.IdTipoIncentivo,
                IdCompania = i.IdCompania,
                Codigo = i.Codigo,
                Descripcion = i.Descripcion,
                Activo = i.Activo,
                FechaCreacion = i.FechaCreacion
            })
            .ToListAsync(cancellationToken);

        return lista;
    }

    public async Task<IncentivoInfo?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var cadenaConexion = await _servicioKeyVault.ObtenerSecretoAsync(_nombreSecreto);
        var opciones = new DbContextOptionsBuilder<IncentivoConsultaDbContext>()
            .UseSqlServer(cadenaConexion)
            .Options;

        await using var context = new IncentivoConsultaDbContext(opciones);

        var entidad = await context.Incentivos
            .AsNoTracking()
            .Where(i => i.Id == id)
            .Select(i => new IncentivoInfo
            {
                Id = i.Id,
                IdTipoIncentivo = i.IdTipoIncentivo,
                IdCompania = i.IdCompania,
                Codigo = i.Codigo,
                Descripcion = i.Descripcion,
                Activo = i.Activo,
                FechaCreacion = i.FechaCreacion
            })
            .FirstOrDefaultAsync(cancellationToken);

        return entidad;
    }
}
