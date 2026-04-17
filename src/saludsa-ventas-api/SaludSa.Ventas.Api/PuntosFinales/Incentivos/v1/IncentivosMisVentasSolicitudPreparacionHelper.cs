using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Prepara la solicitud interna de agencia para incentivos «mis ventas» (HTTP y gRPC exportación).
/// </summary>
public static class IncentivosMisVentasSolicitudPreparacionHelper
{
    /// <summary>
    /// Convierte el cuerpo de consulta por ventas en solicitud de agencia y aplica reglas comunes del flujo mis ventas.
    /// </summary>
    /// <param name="cuerpo">Cuerpo recibido; si es <c>null</c> se usa valores por defecto.</param>
    /// <param name="loggerEventGrid">Logger para filtros dinámicos (vendedor opcional).</param>
    /// <returns>Solicitud lista para <see cref="SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos.IConsultarIncentivosPorAgenciaCasoDeUso"/>.</returns>
    public static ConsultarIncentivosPorAgenciaRequest PrepararSolicitudAgencia(
        ConsultarIncentivosPorVentasRequest? cuerpo,
        ILoggerPort loggerEventGrid)
    {
        ArgumentNullException.ThrowIfNull(loggerEventGrid);
        var baseVentas = cuerpo ?? new ConsultarIncentivosPorVentasRequest();
        var solicitud = baseVentas.ToAgenciaRequest();
        AplicarPreparacionComun(solicitud, loggerEventGrid);
        return solicitud;
    }

    private static void AplicarPreparacionComun(ConsultarIncentivosPorAgenciaRequest request, ILoggerPort loggerEventGrid)
    {
        if (string.IsNullOrEmpty(request.IdCompania))
        {
            request.IdCompania = request.CompaniaId;
        }

        if (string.IsNullOrEmpty(request.CompaniaId) && !string.IsNullOrEmpty(request.IdCompania))
        {
            request.CompaniaId = request.IdCompania;
        }

        FiltrosIncentivosPorAgenciaHelper.AplicarFiltrosDinamicos(request);
        IncentivosMisVentasFiltroVendedorConsultaDinamicoHelper.AplicarIdVendedorDesdeFiltrosDinamicosSiViene(
            request,
            loggerEventGrid);
        request.ExcluirCubEnPrecargaIncentivosPorAgencia = false;
        request.UsarEjecutivosDesdePresupuestoIncentivos = true;
    }
}
