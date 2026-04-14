using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Convierte líneas de cálculo Core de cobros por agrupación al contrato JSON de <c>incentivo-mis-ventas</c>.
/// </summary>
public static class IncentivosMisVentasCobrosAgrupacionLineasApiMapeoHelper
{
    private const int TamanoPaginaDetalleCobrosPorDefecto = 10;

    /// <summary>
    /// Mapea valores numéricos por mes a <see cref="IncentivosMisVentasLineaMetricaDto"/> con formato decimal, detalle habilitado y
    /// <see cref="IncentivosMisVentasCeldaMesDto.Paginado"/> por celda (total de ventas en el cubo para ese mes y línea).
    /// </summary>
    public static List<IncentivosMisVentasLineaMetricaDto> MapearALineasMetricas(
        IReadOnlyList<IncentivosMisVentasCobrosAgrupacionLineaCalculoDto>? lineas)
    {
        if (lineas == null || lineas.Count == 0)
        {
            return new List<IncentivosMisVentasLineaMetricaDto>();
        }

        var salida = new List<IncentivosMisVentasLineaMetricaDto>(lineas.Count);
        foreach (var linea in lineas)
        {
            var cantidades = linea.CantidadRegistrosDetallePorMes;
            var celdas = new List<IncentivosMisVentasCeldaMesDto>(linea.ValoresPorMes.Count);
            for (var i = 0; i < linea.ValoresPorMes.Count; i++)
            {
                var v = linea.ValoresPorMes[i];
                var totalRegistros = (cantidades != null && i < cantidades.Count)
                    ? Math.Max(0, cantidades[i])
                    : 0;
                celdas.Add(new IncentivosMisVentasCeldaMesDto
                {
                    Numero = v,
                    Paginado = CrearPaginadoResumenDetalle(totalRegistros, TamanoPaginaDetalleCobrosPorDefecto)
                });
            }

            salida.Add(new IncentivosMisVentasLineaMetricaDto
            {
                Codigo = linea.Codigo,
                ConceptoCalculo = linea.ConceptoCalculo,
                FormatoValores = "decimal",
                EsAlerta = false,
                PermiteDetalle = true,
                CeldasPorMes = celdas
            });
        }

        return salida;
    }

    private static InformacionPaginacion CrearPaginadoResumenDetalle(int totalRegistros, int tamanoPagina)
    {
        var total = Math.Max(0, totalRegistros);
        var tam = tamanoPagina > 0 ? tamanoPagina : TamanoPaginaDetalleCobrosPorDefecto;
        var totalPaginas = total <= 0 ? 0 : (int)Math.Ceiling(total / (double)tam);
        return new InformacionPaginacion(total, 1, tam, totalPaginas);
    }
}
