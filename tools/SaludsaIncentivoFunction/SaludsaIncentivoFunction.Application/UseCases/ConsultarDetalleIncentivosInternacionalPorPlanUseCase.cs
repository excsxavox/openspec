using SaludSa.IncentivoFunction.Application.Diagnostico;
using SaludSa.IncentivoFunction.Application.Puertos;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Application.UseCases;

/// <summary>
/// Caso de uso que consulta el detalle de incentivos Internacional por (idVendedor o idGerente) y plan.
/// </summary>
public class ConsultarDetalleIncentivosInternacionalPorPlanUseCase : IConsultarDetalleIncentivosInternacionalPorPlanUseCase
{
    private readonly IVentasInternacionalConsultaPort _port;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public ConsultarDetalleIncentivosInternacionalPorPlanUseCase(IVentasInternacionalConsultaPort port)
    {
        _port = port ?? throw new ArgumentNullException(nameof(port));
    }

    /// <inheritdoc />
    public async Task<IEnumerable<DetalleIncentivosInternacionalPorPlanInfo>> EjecutarAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default)
    {
        if (DetalleInternacionalTrazas.Habilitada)
        {
            Console.WriteLine(
                $"[NEXSA_TRACE] PorPlan.IN compania={filtro.IdCompania} perfil={filtro.CodigoPerfil ?? "null"} " +
                $"v={filtro.IdsVendedores?.Count ?? 0} g={filtro.IdsGerentes?.Count ?? 0} " +
                $"lugares={filtro.IdsLugares?.Count ?? 0} parametros={filtro.Parametros.Count}");
        }

        try
        {
            var r = await _port.ConsultarDetalleInternacionalPorPlanAsync(filtro, cancellationToken)
                .ConfigureAwait(false);
            if (DetalleInternacionalTrazas.Habilitada)
            {
                var n = r is ICollection<DetalleIncentivosInternacionalPorPlanInfo> c ? c.Count : r.Count();
                Console.WriteLine($"[NEXSA_TRACE] PorPlan.OUT filas={n}");
            }

            return r;
        }
        catch (Exception ex)
        {
            if (DetalleInternacionalTrazas.Habilitada)
                Console.WriteLine($"[NEXSA_TRACE] PorPlan.ERROR {ex.GetType().Name}: {ex.Message}\n{ex}");
            throw;
        }
    }
}
