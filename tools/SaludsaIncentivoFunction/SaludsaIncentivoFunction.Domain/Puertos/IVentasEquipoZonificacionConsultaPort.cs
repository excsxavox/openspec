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
}
