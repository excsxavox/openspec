using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Proveedores.Aplicacion.Puertos;
using static SaludSa.Ventas.Core.Proveedores.Domain.Enum;

namespace SaludSa.Ventas.Core.Proveedores.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear una solicitud de asistencia en CustomerSupport.
/// Valida el tipo de asistencia y delega la llamada al servicio externo.
/// </summary>
public class CrearSolicitudAsistenciaCasoDeUso : ICrearSolicitudAsistenciaCasoDeUso
{
    private readonly IServicioCrearSolicitudAsistenciaCustomerSupport _servicio;

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="CrearSolicitudAsistenciaCasoDeUso"/>.
    /// </summary>
    /// <param name="servicio">Servicio que comunica con CustomerSupport vía gRPC.</param>
    public CrearSolicitudAsistenciaCasoDeUso(IServicioCrearSolicitudAsistenciaCustomerSupport servicio)
    {
        _servicio = servicio ?? throw new ArgumentNullException(nameof(servicio));
    }

    /// <inheritdoc />
    public async Task<CrearSolicitudAsistenciaResponse?> EjecutarAsync(
        int contractId,
        TipoAsistencia requestTypeId,
        int userId,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(typeof(TipoAsistencia), requestTypeId))
            throw new ArgumentException($"El tipo de asistencia '{requestTypeId}' no es válido.", nameof(requestTypeId));

        return await _servicio.CrearSolicitudAsistenciaAsync(
            contractId,
            (int)requestTypeId,
            userId,
            cancellationToken);
    }
}
