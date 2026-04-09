using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultas de incentivos por puntos en el microservicio de ventas (sin orquestador ni Function).
/// </summary>
public interface IConsultarIncentivosPuntosCasoDeUso
{
    /// <summary>
    /// Resumen de puntos por mes calendario (serie mensual dentro del período).
    /// </summary>
    Task<RespuestaConsultaRepositorio<IncentivosPuntosResumenMesFilaDto>> ConsultarResumenPorMesAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Detalle listado del período para múltiples vendedores o gerentes.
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
