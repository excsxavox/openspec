using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Convierte el catálogo de referencias por puntos (agrupación + multiplicador) en filas de la tarjeta «Valor por producto (puntos)».
/// </summary>
public static class IncentivosMisVentasReferenciasPuntosPorProductoDesdeCatalogoHelper
{
    /// <summary>
    /// Mapea cada entrada del catálogo a <see cref="IncentivosMisVentasProductoPuntosDto"/>; si no hay multiplicador resuelto, <c>Puntos</c> queda en cero.
    /// </summary>
    /// <param name="referencias">Salida de <c>IncentivosReferenciasCatalogoPuntosDesdeParametrosHelper</c>.</param>
    /// <returns>Lista con <c>Orden</c> secuencial a partir de cero.</returns>
    public static List<IncentivosMisVentasProductoPuntosDto> MapearDesdeReferenciasCatalogo(
        IReadOnlyList<ReferenciasCatalogoPuntosDto>? referencias)
    {
        if (referencias == null || referencias.Count == 0)
        {
            return new List<IncentivosMisVentasProductoPuntosDto>();
        }

        var orden = 0;
        var lista = new List<IncentivosMisVentasProductoPuntosDto>(referencias.Count);
        foreach (var r in referencias)
        {
            lista.Add(new IncentivosMisVentasProductoPuntosDto
            {
                NombreProducto = r.Nombre ?? string.Empty,
                Puntos = r.Multiplicador ?? 0m,
                CodigoProducto = string.IsNullOrEmpty(r.Id) ? null : r.Id,
                Orden = orden++
            });
        }

        return lista;
    }
}
