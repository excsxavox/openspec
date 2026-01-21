using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.CasosDeUso;

public class ActualizarMetodoPagoClienteCasoDeUso : IActualizarMetodoPagoClienteCasoDeUso
{
    private readonly IMetodoPagoClienteRepositorio _repositorio;
    private readonly ISeguridadGrpcClient _seguridadGrpcClient;
    private readonly ILogger<ActualizarMetodoPagoClienteCasoDeUso> _logger;

    public ActualizarMetodoPagoClienteCasoDeUso(
        IMetodoPagoClienteRepositorio repositorio,
        ISeguridadGrpcClient seguridadGrpcClient,
        ILogger<ActualizarMetodoPagoClienteCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _seguridadGrpcClient = seguridadGrpcClient ?? throw new ArgumentNullException(nameof(seguridadGrpcClient));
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

            // Extraer últimos 4 dígitos desencriptando si es necesario
            string? ultimos4DigitosTarjeta = null;
            string? ultimos4DigitosCuenta = null;

            if (request.TarjetaCredito != null && !string.IsNullOrWhiteSpace(request.TarjetaCredito.NumeroTarjeta))
            {
                try
                {
                    // Desencriptar el número de tarjeta cifrado con RSA
                    var numeroPlano = await _seguridadGrpcClient.DesencriptarRSAAsync(
                        request.TarjetaCredito.NumeroTarjeta, cancellationToken);
                    
                    // Extraer los últimos 4 dígitos del número desencriptado
                    ultimos4DigitosTarjeta = MetodoPagoJsonHelper.ExtraerUltimos4Digitos(numeroPlano);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, 
                        "No se pudo desencriptar el número de tarjeta para extraer los últimos 4 dígitos. " +
                        "Se intentará extraer del número cifrado directamente.");
                    // Si falla la desencriptación, intentar extraer del número cifrado (puede no funcionar correctamente)
                    ultimos4DigitosTarjeta = MetodoPagoJsonHelper.ExtraerUltimos4Digitos(request.TarjetaCredito.NumeroTarjeta);
                }
            }

            if (request.TransferenciaBancaria != null && !string.IsNullOrWhiteSpace(request.TransferenciaBancaria.NumeroCuenta))
            {
                try
                {
                    // Desencriptar el número de cuenta cifrado con RSA
                    var numeroPlano = await _seguridadGrpcClient.DesencriptarRSAAsync(
                        request.TransferenciaBancaria.NumeroCuenta, cancellationToken);
                    
                    // Extraer los últimos 4 dígitos del número desencriptado
                    ultimos4DigitosCuenta = MetodoPagoJsonHelper.ExtraerUltimos4Digitos(numeroPlano);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, 
                        "No se pudo desencriptar el número de cuenta para extraer los últimos 4 dígitos. " +
                        "Se intentará extraer del número cifrado directamente.");
                    // Si falla la desencriptación, intentar extraer del número cifrado (puede no funcionar correctamente)
                    ultimos4DigitosCuenta = MetodoPagoJsonHelper.ExtraerUltimos4Digitos(request.TransferenciaBancaria.NumeroCuenta);
                }
            }

            // Serializar información específica a JSON usando helper compartido con los últimos 4 dígitos
            string informacionMetodoPagoJson = MetodoPagoJsonHelper.SerializarInformacionMetodoPago(
                request.TarjetaCredito,
                request.TransferenciaBancaria,
                ultimos4DigitosTarjeta,
                ultimos4DigitosCuenta);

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

            return Resultado<ActualizarMetodoPagoClienteResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al actualizar método de pago de cliente: {Mensaje}", ex.Message);
            }
            return Resultado<ActualizarMetodoPagoClienteResponse>.Fallo(
                $"Error al actualizar método de pago de cliente: {ex.Message}");
        }
    }
}
