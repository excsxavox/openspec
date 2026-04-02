using SaludSa.IncentivoFunction.Domain.Entidades;

namespace SaludSa.IncentivoFunction.Domain.Puertos;

/// <summary>
/// Puerto de salida: métricas de equipo desde <c>ZonificacionVenta</c> (p. ej. comisionados por gerente).
/// </summary>
public interface IVentasEquipoZonificacionConsultaPort
{
    /// <summary>
    /// Cuenta vendedores COMISIONA en el equipo de cada gerente en el período del filtro.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, int>> ContarComisionadosEquipoPorGerenteAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista los lugares donde el usuario tuvo rol GERENTE en <c>ZonificacionVenta</c> solapando el período del filtro
    /// (misma carga de zonificación que el resto del informe).
    /// </summary>
    /// <param name="filtro">Filtro del informe (compañía, fechas, lugares o usuarios según contrato).</param>
    /// <param name="idUsuario">Identificador del gerente.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lugares ordenados; vacío si el usuario no es gerente en ningún lugar del alcance cargado.</returns>
    Task<IReadOnlyList<Guid>> ObtenerIdsLugaresDondeUsuarioEsGerenteEnPeriodoAsync(
        FiltroVentasResumen filtro,
        Guid idUsuario,
        CancellationToken cancellationToken = default);
}
