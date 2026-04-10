using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultas de incentivos por puntos en el microservicio de ventas (sin orquestador ni Function).
/// </summary>
public interface IConsultarIncentivosPuntosCasoDeUso
{
    /// <summary>
    /// Resumen de puntos por mes calendario. Si el rango abarca varios meses, consulta cada mes al repositorio y concatena las filas (una fila por vendedor y mes).
    /// </summary>
    Task<RespuestaConsultaRepositorio<IncentivosPuntosResumenMesFilaDto>> ConsultarResumenPorMesAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Detalle listado del período para múltiples vendedores o gerentes. Si el rango abarca varios meses, consulta cada mes al repositorio y concatena las filas (orden cronológico por mes).
    /// </summary>
    Task<RespuestaConsultaRepositorio<IncentivosPuntosDetalleListadoFilaDto>> ConsultarDetalleListadoAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Detalle por una sola persona (validación de un vendedor o un gerente pendiente de reglas de negocio).
    /// </summary>
    Task<RespuestaConsultaRepositorio<IncentivosPuntosDetallePorPersonaDto>> ConsultarDetallePorPersonaAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default);
}
