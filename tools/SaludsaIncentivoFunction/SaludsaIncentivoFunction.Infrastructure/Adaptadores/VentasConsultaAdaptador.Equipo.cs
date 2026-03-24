using Microsoft.EntityFrameworkCore;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Infrastructure;
using SaludSa.IncentivoFunction.Infrastructure.DbContext;

namespace SaludSa.IncentivoFunction.Infrastructure.Adaptadores;

public partial class VentasConsultaAdaptador
{
    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<Guid, int>> ContarComisionadosEquipoPorGerenteAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default)
    {
        var cadenaConexion = await _servicioKeyVault.ObtenerSecretoAsync(_nombreSecreto);
        var dbOptions = new DbContextOptionsBuilder<VentasConsultaDbContext>()
            .UseSqlServer(cadenaConexion)
            .Options;

        await using var context = new VentasConsultaDbContext(dbOptions);
        var zonas = await VentasConsultaAdaptadorZonificacion.CargarZonificacionActivaAsync(
            context, filtro.IdCompania, cancellationToken);

        if (filtro.IdsGerentes == null || filtro.IdsGerentes.Count == 0)
            return new Dictionary<Guid, int>();

        return filtro.IdsGerentes
            .Where(idGerente => idGerente != Guid.Empty)
            .GroupBy(idGerente => idGerente)
            .ToDictionary(
                g => g.Key,
                g => ZonificacionVentaPerfilHelper.ContarComisionadosEnEquipoDeGerente(
                    zonas, filtro.IdCompania, g.Key, filtro.FechaInicio, filtro.FechaFin));
    }
}
