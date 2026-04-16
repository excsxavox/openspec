using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Puerto de salida que obtiene filas agregadas de incentivos por puntos desde ventas, CUB, digitalización y parametrización.
/// </summary>
public interface IIncentivosPuntosConsultaRepositorio
{
    /// <summary>
    /// Serie por mes calendario y vendedor (misma semántica de puntos cobrados/digitalizados que incentivos por agencia).
    /// </summary>
    Task<List<IncentivosPuntosResumenMesFilaDto>> ObtenerResumenPorMesAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Listado agregado por vendedor en el período con desglose por plan.
    /// </summary>
    Task<List<IncentivosPuntosDetalleListadoFilaDto>> ObtenerDetalleListadoAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Detalle para una persona (el llamador debe acotar la solicitud a un solo vendedor o gerente).
    /// </summary>
    Task<List<IncentivosPuntosDetallePorPersonaDto>> ObtenerDetallePorPersonaAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default);
}
