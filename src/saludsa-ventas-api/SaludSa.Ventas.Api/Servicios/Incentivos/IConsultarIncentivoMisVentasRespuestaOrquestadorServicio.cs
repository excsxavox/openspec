using SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.Servicios.Incentivos;

/// <summary>
/// Orquesta la construcción de la respuesta de incentivos «mis ventas» para HTTP y exportación gRPC (sin detalle por celda).
/// </summary>
public interface IConsultarIncentivoMisVentasRespuestaOrquestadorServicio
{
    /// <summary>
    /// Ejecuta la consulta por agencia una sola vez, enriquece con tramos, referencias y líneas de cobros, y devuelve respuesta y salida cruda.
    /// </summary>
    /// <param name="solicitudAgencia">Solicitud ya preparada (filtros dinámicos, CUB, presupuesto, etc.).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta alineada a <c>POST incentivo-mis-ventas/consultar</c> y salida por agencia para detalle opcional.</returns>
    Task<ConsultaIncentivoMisVentasResultadoOrquestacion> EjecutarAsync(
        ConsultarIncentivosPorAgenciaRequest solicitudAgencia,
        CancellationToken cancellationToken);
}
