using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;

/// <summary>
/// Helper compartido para procesar métodos de pago (extraer últimos 4 dígitos y serializar)
/// Elimina duplicación de código entre AgregarMetodoPagoClienteCasoDeUso, GuardarVentaCompletaCasoDeUso,
/// ActualizarIntervinienteCompletaCasoDeUso y GuardarIntervinienteCompletaCasoDeUso
/// </summary>
public static class MetodoPagoProcesamientoHelper
{
    /// <summary>
    /// Procesa un método de pago: extrae los últimos 4 dígitos (si es necesario) y serializa la información a JSON
    /// </summary>
    /// <param name="tarjetaCredito">Datos de tarjeta de crédito (opcional)</param>
    /// <param name="transferenciaBancaria">Datos de transferencia bancaria (opcional)</param>
    /// <param name="idCatTipoMetodoPago">Código del tipo de método de pago</param>
    /// <param name="seguridadGrpcClient">Cliente gRPC para desencriptación (opcional)</param>
    /// <param name="logger">Logger para registrar errores (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>JSON string con la información del método de pago serializada</returns>
    public static async Task<string> ProcesarYSerializarMetodoPagoAsync<T>(
        TarjetaCreditoRequest? tarjetaCredito,
        TransferenciaBancariaRequest? transferenciaBancaria,
        string? idCatTipoMetodoPago,
        ISeguridadGrpcClient? seguridadGrpcClient,
        ILogger<T>? logger,
        CancellationToken cancellationToken = default)
    {
        // Los últimos 4 dígitos ahora vienen desde el frontend en el request
        // Solo intentar desencriptar si no están presentes en el request
        string? ultimos4DigitosTarjeta = null;
        string? ultimos4DigitosCuenta = null;

        if (tarjetaCredito != null && string.IsNullOrWhiteSpace(tarjetaCredito.Ultimos4Digitos))
        {
            // Solo desencriptar si no vienen los últimos 4 dígitos desde el frontend
            if (seguridadGrpcClient != null && logger != null)
            {
                var ultimos4Digitos = await MetodoPagoDesencriptacionHelper.ExtraerUltimos4DigitosAsync(
                    tarjetaCredito,
                    null,
                    seguridadGrpcClient,
                    logger,
                    cancellationToken);
                ultimos4DigitosTarjeta = ultimos4Digitos.Tarjeta;
            }
        }
        else if (tarjetaCredito != null)
        {
            ultimos4DigitosTarjeta = tarjetaCredito.Ultimos4Digitos;
        }

        if (transferenciaBancaria != null && string.IsNullOrWhiteSpace(transferenciaBancaria.Ultimos4Digitos))
        {
            // Solo desencriptar si no vienen los últimos 4 dígitos desde el frontend
            if (seguridadGrpcClient != null && logger != null)
            {
                var ultimos4Digitos = await MetodoPagoDesencriptacionHelper.ExtraerUltimos4DigitosAsync(
                    null,
                    transferenciaBancaria,
                    seguridadGrpcClient,
                    logger,
                    cancellationToken);
                ultimos4DigitosCuenta = ultimos4Digitos.Cuenta;
            }
        }
        else if (transferenciaBancaria != null)
        {
            ultimos4DigitosCuenta = transferenciaBancaria.Ultimos4Digitos;
        }

        // Serializar información específica a JSON usando helper compartido con los últimos 4 dígitos
        return MetodoPagoJsonHelper.SerializarInformacionMetodoPago(
            tarjetaCredito,
            transferenciaBancaria,
            idCatTipoMetodoPago,
            ultimos4DigitosTarjeta,
            ultimos4DigitosCuenta);
    }
}
