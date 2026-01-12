using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

public class ActualizarMetodoPagoCasoDeUso : IActualizarMetodoPagoCasoDeUso
{
    private readonly IMetodoPagoRepositorio _repositorio;
    private readonly ILogger<ActualizarMetodoPagoCasoDeUso> _logger;

    public ActualizarMetodoPagoCasoDeUso(
        IMetodoPagoRepositorio repositorio,
        ILogger<ActualizarMetodoPagoCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Resultado<ActualizarMetodoPagoResponse>> EjecutarAsync(
        ActualizarMetodoPagoRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validaciones
            if (request.IdVentas == Guid.Empty)
            {
                return Resultado<ActualizarMetodoPagoResponse>.Fallo(
                    "El ID de venta es requerido");
            }

            if (string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago))
            {
                return Resultado<ActualizarMetodoPagoResponse>.Fallo(
                    "El tipo de método de pago es requerido");
            }

            // Validar existencia primero (sin tracking)
            var metodoPagoExistente = await _repositorio.ObtenerPorIdAsync(
                request.IdMetodosPago,
                cancellationToken);

            if (metodoPagoExistente == null)
            {
                return Resultado<ActualizarMetodoPagoResponse>.Fallo(
                    $"No se encontró el método de pago con ID {request.IdMetodosPago}");
            }

            if (!metodoPagoExistente.Activo)
            {
                return Resultado<ActualizarMetodoPagoResponse>.Fallo(
                    "No se puede actualizar un método de pago inactivo");
            }

            // Obtener con tracking para actualizar
            var metodoPagoParaActualizar = await _repositorio.ObtenerPorIdConTrackingAsync(
                request.IdMetodosPago,
                cancellationToken);

            if (metodoPagoParaActualizar == null)
            {
                return Resultado<ActualizarMetodoPagoResponse>.Fallo(
                    $"No se encontró el método de pago con ID {request.IdMetodosPago}");
            }

            // Serializar información específica a JSON
            string informacionMetodoPagoJson = string.Empty;
            
            if (request.TarjetaCredito != null)
            {
                var tarjetaInfo = new
                {
                    NumeroTarjeta = request.TarjetaCredito.NumeroTarjeta,
                    TitularTarjeta = request.TarjetaCredito.TitularTarjeta,
                    FechaExpiracion = request.TarjetaCredito.FechaExpiracion,
                    TipoTarjeta = request.TarjetaCredito.TipoTarjeta
                };
                informacionMetodoPagoJson = JsonSerializer.Serialize(tarjetaInfo);
            }
            else if (request.TransferenciaBancaria != null)
            {
                var transferenciaInfo = new
                {
                    NombreBanco = request.TransferenciaBancaria.NombreBanco,
                    NumeroCuenta = request.TransferenciaBancaria.NumeroCuenta,
                    TipoCuenta = request.TransferenciaBancaria.TipoCuenta
                };
                informacionMetodoPagoJson = JsonSerializer.Serialize(transferenciaInfo);
            }

            // Actualizar propiedades
            metodoPagoParaActualizar.IdCatTipoMetodoPago = request.IdCatTipoMetodoPago;
            metodoPagoParaActualizar.InformacionMetodoPago = informacionMetodoPagoJson;
            metodoPagoParaActualizar.Observaciones = request.Observaciones;
            metodoPagoParaActualizar.FechaModificacion = DateTime.UtcNow;
            metodoPagoParaActualizar.UsuarioModificacion = usuarioAuditoria;

            // Guardar cambios
            var metodoPagoActualizado = await _repositorio.ActualizarAsync(metodoPagoParaActualizar, cancellationToken);

            var response = new ActualizarMetodoPagoResponse
            {
                IdMetodosPago = metodoPagoActualizado.IdMetodosPago,
                FechaModificacion = metodoPagoActualizado.FechaModificacion!.Value
            };

            _logger.LogInformation(
                "Método de pago actualizado exitosamente. IdMetodosPago: {IdMetodosPago}",
                metodoPagoActualizado.IdMetodosPago);

            return Resultado<ActualizarMetodoPagoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar método de pago: {Mensaje}", ex.Message);
            return Resultado<ActualizarMetodoPagoResponse>.Fallo(
                $"Error al actualizar método de pago: {ex.Message}");
        }
    }
}
