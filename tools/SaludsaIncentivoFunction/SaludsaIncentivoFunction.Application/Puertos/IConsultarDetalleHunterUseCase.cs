using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Application.Puertos;

/// <summary>
/// Caso de uso para consultar el detalle de incentivos Hunter (por vendedor con/sin presupuesto o por gerente con número de vendedores).
/// </summary>
public interface IConsultarDetalleHunterUseCase
{
    /// <summary>
    /// Ejecuta la consulta de detalle Hunter con el filtro indicado.
    /// </summary>
    /// <param name="filtro">Filtro de ventas (compañía, período, vendedores, lugares, parametros, codigoPerfil, gerentesVendedores).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de detalle por vendedor o por gerente según codigoPerfil.</returns>
    Task<IEnumerable<DetalleIncentivosHunterInfo>> EjecutarAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default);
}
