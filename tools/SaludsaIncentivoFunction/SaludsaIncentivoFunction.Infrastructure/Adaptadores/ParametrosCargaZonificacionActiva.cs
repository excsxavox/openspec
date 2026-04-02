namespace SaludSa.IncentivoFunction.Infrastructure.Adaptadores;

/// <summary>
/// Agrupa los criterios para cargar filas activas de <c>ZonificacionVenta</c> recortadas al período del informe.
/// </summary>
/// <param name="IdCompania">Identificador de la compañía.</param>
/// <param name="FechaInicioReporte">Inicio del período del informe (inclusive).</param>
/// <param name="FechaFinReporte">Fin del período del informe (exclusivo), igual que <see cref="SaludSa.IncentivoFunction.Domain.Entidades.FiltroVentasResumen.FechaFin"/>.</param>
/// <param name="CodigoPerfilInforme">Perfil del usuario o informe; ver <see cref="SaludSa.IncentivoFunction.Infrastructure.ZonificacionVentaPerfilHelper.DebeFiltrarPorCodigoPerfilEnConsultaZonificacion"/>.</param>
/// <param name="IdsLugaresInforme">Si trae elementos, limita la consulta a esos <c>IdLugar</c>.</param>
/// <param name="IdsUsuariosInforme">Si trae elementos, limita la consulta a esos <c>IdUsuario</c> (gerentes y/o vendedores del filtro).</param>
internal sealed record ParametrosCargaZonificacionActiva(
    Guid IdCompania,
    DateTime FechaInicioReporte,
    DateTime FechaFinReporte,
    string? CodigoPerfilInforme,
    IReadOnlyList<Guid>? IdsLugaresInforme,
    IReadOnlyList<Guid>? IdsUsuariosInforme);
