using HotChocolate;
using SaludSa.IncentivoFunction.Application.Puertos;
using SaludSa.IncentivoFunction.Domain.Entidades;

namespace SaludSa.IncentivoFunction.Function.GraphQL;

/// <summary>
/// Query raíz de GraphQL para el dominio de Ventas.
/// HotChocolate resuelve [Service] desde el contenedor de DI del request.
/// </summary>
public class VentasQuery
{
    /// <summary>
    /// Resumen de ventas agrupado por año, mes y vendedor.
    /// Filtros opcionales: idVendedores (WHERE IN) e idLugares (WHERE IN).
    /// </summary>
    [GraphQLDescription("Resumen de ventas agrupado por año, mes y vendedor.")]
    public async Task<IEnumerable<VentaResumenInfo>> GetVentasResumen(
        [Service] IConsultarVentasResumenUseCase useCase,
        [GraphQLDescription("Identificador de la compañía (Guid).")] Guid idCompania,
        [GraphQLDescription("Inicio del período (inclusive). Ej: 2024-10-01T00:00:00Z")] DateTime fechaInicio,
        [GraphQLDescription("Fin del período (exclusive). Ej: 2024-12-01T00:00:00Z")] DateTime fechaFin,
        [GraphQLDescription("Filtrar por lista de vendedores (opcional). WHERE IdVendedor IN (idVendedores).")] List<Guid>? idVendedores,
        [GraphQLDescription("Filtrar por lista de lugares (opcional). WHERE IdLugar IN (idLugares).")] List<Guid>? idLugares,
        [GraphQLDescription("Lista de parámetros de incentivo para filtrar (opcional).")] List<ParametroIncentivoInput>? parametros,
        CancellationToken cancellationToken)
    {
        var parametrosDominio = parametros?
            .Select(p => new ParametroIncentivoFiltro(p.Valor, p.Parametro, p.TipoParametro, p.CalculoExtra));

        var filtro = new FiltroVentasResumen(
            idCompania, fechaInicio, fechaFin,
            idVendedores, idLugares, parametrosDominio);

        return await useCase.EjecutarAsync(filtro, cancellationToken);
    }

    /// <summary>
    /// Resumen de ventas Hunter: por vendedor, cantidades Plan Titular Solo, Plan Titular+Familia y total.
    /// Los IdPlan se envían en parametros (IdPlanTitularSolo, IdPlanTitularFamilia).
    /// </summary>
    [GraphQLDescription("Resumen de ventas Hunter por tipo de plan (Titular Solo / Titular+Familia).")]
    public async Task<IEnumerable<VentaResumenHunterInfo>> GetVentasResumenHunter(
        [Service] IConsultarVentasResumenHunterUseCase useCase,
        [GraphQLDescription("Identificador de la compañía (Guid).")] Guid idCompania,
        [GraphQLDescription("Inicio del período (inclusive).")] DateTime fechaInicio,
        [GraphQLDescription("Fin del período (exclusive).")] DateTime fechaFin,
        [GraphQLDescription("Filtrar por lista de vendedores (opcional).")] List<Guid>? idVendedores,
        [GraphQLDescription("Filtrar por lista de lugares (opcional).")] List<Guid>? idLugares,
        [GraphQLDescription("Lista de parámetros: IdPlanTitularSolo, IdPlanTitularFamilia (Valor = id plan).")] List<ParametroIncentivoInput>? parametros,
        CancellationToken cancellationToken)
    {
        var parametrosDominio = parametros?
            .Select(p => new ParametroIncentivoFiltro(p.Valor, p.Parametro, p.TipoParametro, p.CalculoExtra));

        var filtro = new FiltroVentasResumen(
            idCompania, fechaInicio, fechaFin,
            idVendedores, idLugares, parametrosDominio);

        return await useCase.EjecutarAsync(filtro, cancellationToken);
    }

    /// <summary>
    /// Detalle de incentivos Internacional: por vendedor, total de puntos en el período (sin agrupación por mes).
    /// En parametros: Parametro = plan_id (IdPlan como string), Valor = puntos; se hace match por IdPlan y se suma el Valor.
    /// </summary>
    [GraphQLDescription("Detalle de incentivos Internacional: total de puntos por vendedor (sin agrupación por mes).")]
    public async Task<IEnumerable<DetalleIncentivosInternacionalInfo>> GetDetalleIncentivosInternacional(
        [Service] IConsultarDetalleIncentivosInternacionalUseCase useCase,
        [GraphQLDescription("Identificador de la compañía (Guid).")] Guid idCompania,
        [GraphQLDescription("Inicio del período (inclusive).")] DateTime fechaInicio,
        [GraphQLDescription("Fin del período (exclusive).")] DateTime fechaFin,
        [GraphQLDescription("Filtrar por lista de vendedores (opcional).")] List<Guid>? idVendedores,
        [GraphQLDescription("Filtrar por lista de lugares (opcional).")] List<Guid>? idLugares,
        [GraphQLDescription("Lista desde BD: Parametro = plan_id (IdPlan), Valor = puntos. Se hace match por IdPlan y se suma Valor.")] List<ParametroIncentivoInput>? parametros,
        CancellationToken cancellationToken)
    {
        var parametrosDominio = parametros?
            .Select(p => new ParametroIncentivoFiltro(p.Valor, p.Parametro, p.TipoParametro, p.CalculoExtra));

        var filtro = new FiltroVentasResumen(
            idCompania, fechaInicio, fechaFin,
            idVendedores, idLugares, parametrosDominio);

        return await useCase.EjecutarAsync(filtro, cancellationToken);
    }
}
