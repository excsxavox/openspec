using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Inserta el detalle paginado de cobros por agrupación en la celda correspondiente de la sección principal.
/// </summary>
public static class IncentivosMisVentasConsultaAdjuntarDetalleCobrosAgrupacionHelper
{
    private const string CodigoSeccionTablaPrincipal = "TABLA_INCENTIVOS_PRINCIPAL";

    /// <summary>
    /// Localiza la línea y el mes, sustituye la celda con <see cref="IncentivosMisVentasCeldaMesDto.FilasDetalleCobrosAgrupacion"/> y <see cref="IncentivosMisVentasCeldaMesDto.Paginado"/> del detalle.
    /// </summary>
    /// <returns><c>true</c> si se encontró línea y columna.</returns>
    public static bool IntentarAdjuntar(
        IncentivosMisVentasConsultarRespuestaDto respuesta,
        string codigoLinea,
        string claveMes,
        DatosPaginados<IncentivosMisVentasCobrosAgrupacionDetalleFilaDto> detalle)
    {
        ArgumentNullException.ThrowIfNull(respuesta);
        ArgumentNullException.ThrowIfNull(detalle);

        var seccion = respuesta.Secciones.FirstOrDefault(s =>
            string.Equals(s.Codigo, CodigoSeccionTablaPrincipal, StringComparison.Ordinal));
        if (seccion == null)
        {
            return false;
        }

        var lineas = seccion.Lineas.ToList();
        var indiceLinea = lineas.FindIndex(l =>
            string.Equals(l.Codigo, codigoLinea, StringComparison.Ordinal));
        if (indiceLinea < 0)
        {
            return false;
        }

        var columnas = respuesta.ColumnasMes.ToList();
        var indiceMes = columnas.FindIndex(c =>
            string.Equals(c.Clave, claveMes, StringComparison.Ordinal));
        if (indiceMes < 0)
        {
            return false;
        }

        var linea = lineas[indiceLinea];
        var celdas = linea.CeldasPorMes.ToList();
        if (indiceMes >= celdas.Count)
        {
            return false;
        }

        var anterior = celdas[indiceMes];
        celdas[indiceMes] = new IncentivosMisVentasCeldaMesDto
        {
            Numero = anterior.Numero,
            Texto = anterior.Texto,
            EstadoCumple = anterior.EstadoCumple,
            Paginado = detalle.Paginado,
            FilasDetalleCobrosAgrupacion = detalle.Datos
        };

        lineas[indiceLinea] = new IncentivosMisVentasLineaMetricaDto
        {
            Codigo = linea.Codigo,
            ConceptoCalculo = linea.ConceptoCalculo,
            FormatoValores = linea.FormatoValores,
            EsAlerta = linea.EsAlerta,
            PermiteDetalle = linea.PermiteDetalle,
            CeldasPorMes = celdas
        };

        var secciones = respuesta.Secciones.ToList();
        var indiceSeccion = secciones.FindIndex(s =>
            string.Equals(s.Codigo, CodigoSeccionTablaPrincipal, StringComparison.Ordinal));
        if (indiceSeccion < 0)
        {
            return false;
        }

        var sec = secciones[indiceSeccion];
        secciones[indiceSeccion] = new IncentivosMisVentasSeccionTablaDto
        {
            Codigo = sec.Codigo,
            Titulo = sec.Titulo,
            Orden = sec.Orden,
            Lineas = lineas
        };
        respuesta.Secciones = secciones;
        return true;
    }
}
