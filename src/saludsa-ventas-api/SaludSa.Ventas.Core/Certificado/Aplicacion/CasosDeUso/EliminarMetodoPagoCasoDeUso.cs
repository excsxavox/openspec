using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

public class EliminarMetodoPagoCasoDeUso : IEliminarMetodoPagoCasoDeUso
{
    private readonly IMetodoPagoRepositorio _repositorio;
    private readonly ILogger<EliminarMetodoPagoCasoDeUso> _logger;

    public EliminarMetodoPagoCasoDeUso(
        IMetodoPagoRepositorio repositorio,
        ILogger<EliminarMetodoPagoCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Resultado<EliminarMetodoPagoResponse>> EjecutarAsync(
        EliminarMetodoPagoRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validar existencia primero (sin tracking)
            var metodoPagoExistente = await _repositorio.ObtenerPorIdAsync(
                request.IdMetodosPago,
                cancellationToken);

            if (metodoPagoExistente == null)
            {
                return Resultado<EliminarMetodoPagoResponse>.Fallo(
                    $"No se encontró el método de pago con ID {request.IdMetodosPago}");
            }

            if (!metodoPagoExistente.Activo)
            {
                return Resultado<EliminarMetodoPagoResponse>.Fallo(
                    "El método de pago ya está inactivo");
            }

            // Obtener con tracking para actualizar
            var metodoPago = await _repositorio.ObtenerPorIdConTrackingAsync(
                request.IdMetodosPago,
                cancellationToken);

            if (metodoPago == null)
            {
                return Resultado<EliminarMetodoPagoResponse>.Fallo(
                    $"No se encontró el método de pago con ID {request.IdMetodosPago}");
            }

            // Soft delete
            metodoPago.Activo = false;
            metodoPago.FechaEliminacion = DateTime.UtcNow;
            metodoPago.UsuarioEliminacion = usuarioAuditoria;
            metodoPago.FechaModificacion = DateTime.UtcNow;
            metodoPago.UsuarioModificacion = usuarioAuditoria;

            // Guardar cambios (usando ActualizarAsync para soft delete)
            await _repositorio.ActualizarAsync(metodoPago, cancellationToken);

            var response = new EliminarMetodoPagoResponse
            {
                IdMetodosPago = metodoPago.IdMetodosPago,
                FechaEliminacion = metodoPago.FechaEliminacion!.Value
            };

            _logger.LogInformation(
                "Método de pago eliminado exitosamente. IdMetodosPago: {IdMetodosPago}",
                metodoPago.IdMetodosPago);

            return Resultado<EliminarMetodoPagoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar método de pago: {Mensaje}", ex.Message);
            return Resultado<EliminarMetodoPagoResponse>.Fallo(
                $"Error al eliminar método de pago: {ex.Message}");
        }
    }
}
