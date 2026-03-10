using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using static SaludSa.Ventas.Core.Proveedores.Domain.Enum;

namespace SaludSa.Ventas.Core.Proveedores.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para crear una solicitud de asistencia en CustomerSupport.
/// </summary>
public interface ICrearSolicitudAsistenciaCasoDeUso
{
    /// <summary>
    /// Ejecuta la creación de una solicitud de asistencia.
    /// </summary>
    /// <param name="contractId">ID del contrato.</param>
    /// <param name="requestTypeId">Tipo de asistencia solicitada.</param>
    /// <param name="userId">ID del usuario autenticado (obtenido del claim id_affinity).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta del servicio externo, o null si no se pudo completar.</returns>
    /// <exception cref="ArgumentException">Si <paramref name="requestTypeId"/> no es un valor definido en <see cref="TipoAsistencia"/>.</exception>
    Task<CrearSolicitudAsistenciaResponse?> EjecutarAsync(
        int contractId,
        TipoAsistencia requestTypeId,
        int userId,
        CancellationToken cancellationToken = default);
}
