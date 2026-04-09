using SaludSa.Compartido.Aplicacion.Abstracciones;
using ZonificacionVentaEntidad = global::SaludSa.Ventas.Core.ZonificacionVenta.Entidades.ZonificacionVenta;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Puerto de salida que combina consultas de zonificación de venta y nombre de perfil para el reporte de incentivos por agencia
/// (ventas realizadas por ejecutivo y resolución de perfil «asesor» en <c>CMP_NUMERO_METAS</c>).
/// Agrupa dependencias para cumplir la regla S107 (máximo 7 parámetros en el constructor del caso de uso que lo consume).
/// </summary>
public interface IIncentivosPorAgenciaZonificacionNombrePerfilPuerto : IObtenerNombrePerfilPorId
{
    /// <summary>
    /// Obtiene las zonificaciones activas del usuario en la compañía indicada.
    /// </summary>
    /// <param name="idUsuario">Identificador del vendedor.</param>
    /// <param name="idCompania">Tenant de negocio.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de filas de zonificación; vacía si no hay datos.</returns>
    Task<List<ZonificacionVentaEntidad>> ObtenerZonificacionesPorUsuarioAsync(
        Guid idUsuario,
        Guid idCompania,
        CancellationToken cancellationToken = default);
}
