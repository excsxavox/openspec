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
}
