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
    /// El parámetro idVendedor es opcional; si se omite devuelve todos los vendedores.
    /// </summary>
    [GraphQLDescription("Resumen de ventas agrupado por año, mes y vendedor.")]
    public async Task<IEnumerable<VentaResumenInfo>> GetVentasResumen(
        [Service] IConsultarVentasResumenUseCase useCase,
        [GraphQLDescription("Identificador de la compañía (Guid).")] Guid idCompania,
        [GraphQLDescription("Inicio del período (inclusive). Ej: 2024-10-01T00:00:00Z")] DateTime fechaInicio,
        [GraphQLDescription("Fin del período (exclusive). Ej: 2024-12-01T00:00:00Z")] DateTime fechaFin,
        [GraphQLDescription("Filtrar por vendedor (opcional).")] Guid? idVendedor,
        [GraphQLDescription("Valor del parámetro de incentivo — IncentivoParametros.Valor (opcional).")] string? valor,
        [GraphQLDescription("Nombre del parámetro de incentivo — IncentivoParametros.Parametro (opcional).")] string? parametro,
        [GraphQLDescription("Tipo del parámetro de incentivo — IncentivoParametros.TipoParametro (opcional).")] string? tipoParametro,
        [GraphQLDescription("Información de cálculo extra — IncentivoParametros.CalculoExtra (opcional).")] string? calculoExtra,
        CancellationToken cancellationToken)
    {
        var filtro = new FiltroVentasResumen(
            idCompania, fechaInicio, fechaFin,
            idVendedor, valor, parametro, tipoParametro, calculoExtra);
        return await useCase.EjecutarAsync(filtro, cancellationToken);
    }
}
