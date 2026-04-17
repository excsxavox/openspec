using System.Text.Json;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Preparación de solicitud y mapeo de respuesta compartidos entre <see cref="IncentivosPorVentasControlador"/> y exportación gRPC.
/// </summary>
public static class IncentivosPorVentasConsultaExportacionHelper
{
    /// <summary>
    /// Normaliza compañía, fusiona filtros dinámicos y marca precarga sin CUB (misma regla que <c>POST .../incentivos-por-ventas/consultar</c>).
    /// </summary>
    /// <param name="cuerpo">Cuerpo HTTP o materializado desde JSON gRPC.</param>
    /// <returns>Solicitud lista para <see cref="IConsultarIncentivosPorAgenciaCasoDeUso"/>.</returns>
    public static ConsultarIncentivosPorAgenciaRequest PrepararSolicitudParaConsulta(ConsultarIncentivosPorVentasRequest? cuerpo)
    {
        var request = (cuerpo ?? new ConsultarIncentivosPorVentasRequest()).ToAgenciaRequest();

        if (string.IsNullOrEmpty(request.IdCompania))
        {
            request.IdCompania = request.CompaniaId;
        }

        if (string.IsNullOrEmpty(request.CompaniaId) && !string.IsNullOrEmpty(request.IdCompania))
        {
            request.CompaniaId = request.IdCompania;
        }

        FiltrosIncentivosPorAgenciaHelper.AplicarFiltrosDinamicos(request);
        request.ExcluirCubEnPrecargaIncentivosPorAgencia = true;
        return request;
    }

    /// <summary>
    /// Clona la solicitud quitando paginación (equivalente a <c>consultar-total</c>).
    /// </summary>
    public static ConsultarIncentivosPorAgenciaRequest ClonarSolicitudSinPaginacion(ConsultarIncentivosPorAgenciaRequest origen)
    {
        return new ConsultarIncentivosPorAgenciaRequest
        {
            IdTenant = origen.IdTenant,
            Periodo = origen.Periodo,
            TipoPeriodo = origen.TipoPeriodo,
            IdLugar = origen.IdLugar?.ToList(),
            Region = origen.Region?.ToList(),
            Zona = origen.Zona?.ToList(),
            Agencia = origen.Agencia?.ToList(),
            SeleccionadoTodos = origen.SeleccionadoTodos?.ToList(),
            FechaInicio = origen.FechaInicio,
            FechaFin = origen.FechaFin,
            IdCompania = origen.IdCompania,
            CompaniaId = origen.CompaniaId,
            FiltrosDinamicos = origen.FiltrosDinamicos == null
                ? null
                : new Dictionary<string, JsonElement>(origen.FiltrosDinamicos),
            Pagina = null,
            TamanoPagina = null,
            ExcluirCubEnPrecargaIncentivosPorAgencia = true,
            IdUsuarioVendedorConsulta = origen.IdUsuarioVendedorConsulta
        };
    }

    /// <summary>
    /// Arma el DTO de respuesta <c>consultar</c> con ciudad/departamento y filas de la UI.
    /// </summary>
    public static IncentivosPorVentasConsultarRespuestaDto MapearConsultarPorVentasRespuesta(
        ConsultarIncentivosPorAgenciaConsultaSalidaDto salida,
        ConsultarIncentivosPorAgenciaRequest solicitud)
    {
        ArgumentNullException.ThrowIfNull(salida);
        ArgumentNullException.ThrowIfNull(solicitud);

        var (ciudad, departamento) = IncentivosPorVentasConsultaEtiquetasGeografiaHelper.ResolverCiudadYDepartamentoDesdeSolicitud(solicitud);
        var filasUi = salida.Filas
            .Select(IncentivosPorVentasConsultaFilaDto.DesdeFilaDominio)
            .ToList();
        return new IncentivosPorVentasConsultarRespuestaDto
        {
            Ciudad = ciudad,
            Departamento = departamento,
            Filas = filasUi,
            Paginado = salida.Paginado
        };
    }

    /// <summary>
    /// Obtiene la fila <c>TOTALES</c> del resultado del caso de uso (misma lógica que el controlador HTTP).
    /// </summary>
    public static FilaTablaIncentivosPorAgenciaDto? ObtenerFilaTotales(List<FilaTablaIncentivosPorAgenciaDto> filas)
    {
        if (filas == null || filas.Count == 0)
        {
            return null;
        }

        var directa = filas.FirstOrDefault(f => f.EsFilaTotales);
        if (directa != null)
        {
            return directa;
        }

        var mensuales = filas.Where(f => !f.EsFilaTotales).ToList();
        if (mensuales.Count == 0)
        {
            return null;
        }

        var copia = new List<FilaTablaIncentivosPorAgenciaDto>(mensuales);
        IncentivosPorAgenciaTablaTotalesHelper.AgregarOReemplazarFilaTotales(copia);
        return copia.FirstOrDefault(f => f.EsFilaTotales);
    }
}
