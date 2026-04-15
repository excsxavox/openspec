using System.Text.Json;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Prepara solicitudes de agencia para incentivos por puntos (<c>consultar</c> y <c>consultar-total</c>).
/// </summary>
public static class IncentivosPorPuntosSolicitudConsultaPreparacionHelper
{
    /// <summary>
    /// Aplica filtros dinámicos, elimina paginación y activa ejecutivos desde presupuesto, alineado a <c>consultar-total</c>.
    /// </summary>
    /// <param name="request">Solicitud ya normalizada en <c>IdCompania</c> / <c>CompaniaId</c>.</param>
    /// <returns>Solicitud lista para <see cref="SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos.IConsultarIncentivosPorAgenciaCasoDeUso"/>.</returns>
    public static ConsultarIncentivosPorAgenciaRequest PrepararSolicitudConsultaIncentivosPorPuntosIgualQueConsultarTotal(
        ConsultarIncentivosPorAgenciaRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        FiltrosIncentivosPorAgenciaHelper.AplicarFiltrosDinamicos(request);
        var solicitudSinPaginacion = ClonarSolicitudAgenciaSinPaginacion(request);
        solicitudSinPaginacion.UsarEjecutivosDesdePresupuestoIncentivos = true;
        solicitudSinPaginacion.IncluirDesgloseVentasRealizadasPorEjecutivo = false;
        solicitudSinPaginacion.ExcluirCubEnPrecargaIncentivosPorAgencia = false;
        return solicitudSinPaginacion;
    }

    private static ConsultarIncentivosPorAgenciaRequest ClonarSolicitudAgenciaSinPaginacion(ConsultarIncentivosPorAgenciaRequest origen)
    {
        return new ConsultarIncentivosPorAgenciaRequest
        {
            IdTenant = origen.IdTenant,
            IdAffinity = origen.IdAffinity,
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
            TamanoPagina = null
        };
    }
}
