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
            context,
            VentasConsultaAdaptadorZonificacion.CrearParametrosCargaZonificacionDesdeFiltro(filtro),
            cancellationToken);

        var idsGerentesInforme = VentasConsultaAdaptadorZonificacion.ResolverIdsGerentesParaInformeInternacional(
            filtro, zonas);
        if (idsGerentesInforme.Count == 0)
            return new Dictionary<Guid, int>();

        return idsGerentesInforme
            .Where(idGerente => idGerente != Guid.Empty)
            .GroupBy(idGerente => idGerente)
            .ToDictionary(
                g => g.Key,
                g => ZonificacionVentaPerfilHelper.ContarComisionadosEnEquipoDeGerente(
                    zonas, filtro.IdCompania, g.Key, filtro.FechaInicio, filtro.FechaFin));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> ObtenerIdsLugaresDondeUsuarioEsGerenteEnPeriodoAsync(
        FiltroVentasResumen filtro,
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        var cadenaConexion = await _servicioKeyVault.ObtenerSecretoAsync(_nombreSecreto);
        var dbOptions = new DbContextOptionsBuilder<VentasConsultaDbContext>()
            .UseSqlServer(cadenaConexion)
            .Options;

        await using var context = new VentasConsultaDbContext(dbOptions);
        var zonas = await VentasConsultaAdaptadorZonificacion.CargarZonificacionActivaAsync(
            context,
            VentasConsultaAdaptadorZonificacion.CrearParametrosCargaZonificacionDesdeFiltro(filtro),
            cancellationToken);

        return ZonificacionVentaPerfilHelper.ObtenerIdsLugaresDondeUsuarioEsGerenteEnPeriodo(
            zonas,
            filtro.IdCompania,
            idUsuario,
            filtro.FechaInicio,
            filtro.FechaFin);
    }
}
