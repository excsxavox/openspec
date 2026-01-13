using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.CasosDeUso;

public class ActualizarMetodoPagoClienteCasoDeUso : IActualizarMetodoPagoClienteCasoDeUso
{
    private readonly IMetodoPagoClienteRepositorio _repositorio;
    private readonly ILogger<ActualizarMetodoPagoClienteCasoDeUso> _logger;

    public ActualizarMetodoPagoClienteCasoDeUso(
        IMetodoPagoClienteRepositorio repositorio,
        ILogger<ActualizarMetodoPagoClienteCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Resultado<ActualizarMetodoPagoClienteResponse>> EjecutarAsync(
        ActualizarMetodoPagoClienteRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validaciones
            if (request.IdClientes == Guid.Empty)
            {
                return Resultado<ActualizarMetodoPagoClienteResponse>.Fallo(
                    "El ID de cliente es requerido");
            }

            if (string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago))
            {
                return Resultado<ActualizarMetodoPagoClienteResponse>.Fallo(
                    "El tipo de método de pago es requerido");
            }

            // Validar existencia primero (sin tracking)
            var metodoPagoExistente = await _repositorio.ObtenerPorIdAsync(
                request.IdMetodosPago,
                cancellationToken);

            if (metodoPagoExistente == null)
            {
                return Resultado<ActualizarMetodoPagoClienteResponse>.Fallo(
                    $"No se encontró el método de pago con ID {request.IdMetodosPago}");
            }

            if (!metodoPagoExistente.Activo)
            {
                return Resultado<ActualizarMetodoPagoClienteResponse>.Fallo(
                    "No se puede actualizar un método de pago inactivo");
            }

            // Obtener con tracking para actualizar
            var metodoPagoParaActualizar = await _repositorio.ObtenerPorIdConTrackingAsync(
                request.IdMetodosPago,
                cancellationToken);

            if (metodoPagoParaActualizar == null)
            {
                return Resultado<ActualizarMetodoPagoClienteResponse>.Fallo(
                    $"No se encontró el método de pago con ID {request.IdMetodosPago}");
            }

            // Serializar información específica a JSON usando helper compartido
            string informacionMetodoPagoJson = MetodoPagoJsonHelper.SerializarInformacionMetodoPago(
                request.TarjetaCredito,
                request.TransferenciaBancaria);

            // Actualizar propiedades
            metodoPagoParaActualizar.IdCatTipoMetodoPago = request.IdCatTipoMetodoPago;
            metodoPagoParaActualizar.InformacionMetodoPago = informacionMetodoPagoJson;
            metodoPagoParaActualizar.Observaciones = request.Observaciones;
            metodoPagoParaActualizar.FechaModificacion = DateTime.UtcNow;
            metodoPagoParaActualizar.UsuarioModificacion = usuarioAuditoria;

            // Guardar cambios
            var metodoPagoActualizado = await _repositorio.ActualizarAsync(metodoPagoParaActualizar, cancellationToken);

            var response = new ActualizarMetodoPagoClienteResponse
            {
                IdMetodosPago = metodoPagoActualizado.IdMetodosPago,
                FechaModificacion = metodoPagoActualizado.FechaModificacion!.Value
            };

            _logger.LogInformation(
                "Método de pago de cliente actualizado exitosamente. IdMetodosPago: {IdMetodosPago}",
                metodoPagoActualizado.IdMetodosPago);

            return Resultado<ActualizarMetodoPagoClienteResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar método de pago de cliente: {Mensaje}", ex.Message);
            return Resultado<ActualizarMetodoPagoClienteResponse>.Fallo(
                $"Error al actualizar método de pago de cliente: {ex.Message}");
        }
    }
}
