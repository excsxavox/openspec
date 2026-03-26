using System;
using System.Text.RegularExpressions;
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
public static partial class MetodoPagoProcesamientoHelper
{
    [GeneratedRegex(@"^\d{4}$")]
    private static partial Regex CuatroDigitosRegex();

    [GeneratedRegex(@"^[A-Za-z0-9+/=]+$")]
    private static partial Regex Base64Regex();

    /// <summary>
    /// Verifica si un string parece estar encriptado (Base64) en lugar de ser los últimos 4 dígitos sin encriptar
    /// </summary>
    private static bool PareceEncriptado(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return false;

        // Si es exactamente 4 dígitos, no está encriptado
        if (CuatroDigitosRegex().IsMatch(valor))
            return false;

        // Si contiene caracteres Base64 típicos y tiene más de 4 caracteres, probablemente está encriptado
        if (valor.Length > 4 && Base64Regex().IsMatch(valor))
            return true;

        return false;
    }

    /// <summary>
    /// Procesa un método de pago: extrae los últimos 4 dígitos (si es necesario) y serializa la información a JSON
    /// </summary>
    /// <param name="tarjetaCredito">Datos de tarjeta de crédito (opcional)</param>
    /// <param name="transferenciaBancaria">Datos de transferencia bancaria (opcional)</param>
    /// <param name="idCatTipoMetodoPago">Código del tipo de método de pago</param>
    /// <param name="seguridadGrpcClient">Cliente gRPC para desencriptación (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>JSON string con la información del método de pago serializada</returns>
    public static async Task<string> ProcesarYSerializarMetodoPagoAsync(
        TarjetaCreditoRequest? tarjetaCredito,
        TransferenciaBancariaRequest? transferenciaBancaria,
        string? idCatTipoMetodoPago,
        ISeguridadGrpcClient? seguridadGrpcClient,
        CancellationToken cancellationToken = default)
    {
        return await ProcesarYSerializarMetodoPagoAsync<object>(
            tarjetaCredito,
            transferenciaBancaria,
            idCatTipoMetodoPago,
            seguridadGrpcClient,
            null,
            cancellationToken);
    }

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
        var ultimos4DigitosTarjeta = await ProcesarUltimos4DigitosTarjetaAsync(
            tarjetaCredito,
            seguridadGrpcClient,
            logger,
            cancellationToken);

        var ultimos4DigitosCuenta = await ProcesarUltimos4DigitosCuentaAsync(
            transferenciaBancaria,
            seguridadGrpcClient,
            logger,
            cancellationToken);

        return MetodoPagoJsonHelper.SerializarInformacionMetodoPago(
            tarjetaCredito,
            transferenciaBancaria,
            idCatTipoMetodoPago,
            ultimos4DigitosTarjeta,
            ultimos4DigitosCuenta);
    }

    /// <summary>
    /// Procesa los últimos 4 dígitos de una tarjeta de crédito, desencriptándolos si es necesario
    /// </summary>
    private static async Task<string?> ProcesarUltimos4DigitosTarjetaAsync<T>(
        TarjetaCreditoRequest? tarjetaCredito,
        ISeguridadGrpcClient? seguridadGrpcClient,
        ILogger<T>? logger,
        CancellationToken cancellationToken)
    {
        if (tarjetaCredito == null)
            return null;

        if (string.IsNullOrWhiteSpace(tarjetaCredito.Ultimos4Digitos))
            return await ExtraerUltimos4DigitosTarjetaAsync(tarjetaCredito, seguridadGrpcClient, logger, cancellationToken);

        if (PareceEncriptado(tarjetaCredito.Ultimos4Digitos))
            return await IntentarDesencriptarUltimos4DigitosTarjetaAsync(tarjetaCredito, seguridadGrpcClient, logger, cancellationToken);

        return tarjetaCredito.Ultimos4Digitos;
    }

    /// <summary>
    /// Procesa los últimos 4 dígitos de una cuenta bancaria, desencriptándolos si es necesario
    /// </summary>
    private static async Task<string?> ProcesarUltimos4DigitosCuentaAsync<T>(
        TransferenciaBancariaRequest? transferenciaBancaria,
        ISeguridadGrpcClient? seguridadGrpcClient,
        ILogger<T>? logger,
        CancellationToken cancellationToken)
    {
        if (transferenciaBancaria == null)
            return null;

        if (string.IsNullOrWhiteSpace(transferenciaBancaria.Ultimos4Digitos))
            return await ExtraerUltimos4DigitosCuentaAsync(transferenciaBancaria, seguridadGrpcClient, logger, cancellationToken);

        if (PareceEncriptado(transferenciaBancaria.Ultimos4Digitos))
            return await IntentarDesencriptarUltimos4DigitosCuentaAsync(transferenciaBancaria, seguridadGrpcClient, logger, cancellationToken);

        return transferenciaBancaria.Ultimos4Digitos;
    }

    /// <summary>
    /// Extrae los últimos 4 dígitos de una tarjeta de crédito desencriptando el número completo
    /// </summary>
    private static async Task<string?> ExtraerUltimos4DigitosTarjetaAsync<T>(
        TarjetaCreditoRequest tarjetaCredito,
        ISeguridadGrpcClient? seguridadGrpcClient,
        ILogger<T>? logger,
        CancellationToken cancellationToken)
    {
        if (seguridadGrpcClient == null || logger == null)
            return null;

        var ultimos4Digitos = await MetodoPagoDesencriptacionHelper.ExtraerUltimos4DigitosAsync(
            tarjetaCredito,
            null,
            seguridadGrpcClient,
            logger,
            cancellationToken);
        return ultimos4Digitos.Tarjeta;
    }

    /// <summary>
    /// Extrae los últimos 4 dígitos de una cuenta bancaria desencriptando el número completo
    /// </summary>
    private static async Task<string?> ExtraerUltimos4DigitosCuentaAsync<T>(
        TransferenciaBancariaRequest transferenciaBancaria,
        ISeguridadGrpcClient? seguridadGrpcClient,
        ILogger<T>? logger,
        CancellationToken cancellationToken)
    {
        if (seguridadGrpcClient == null || logger == null)
            return null;

        var ultimos4Digitos = await MetodoPagoDesencriptacionHelper.ExtraerUltimos4DigitosAsync(
            null,
            transferenciaBancaria,
            seguridadGrpcClient,
            logger,
            cancellationToken);
        return ultimos4Digitos.Cuenta;
    }

    /// <summary>
    /// Intenta desencriptar los últimos 4 dígitos de una tarjeta de crédito, usando el valor proporcionado como fallback
    /// </summary>
    private static async Task<string> IntentarDesencriptarUltimos4DigitosTarjetaAsync<T>(
        TarjetaCreditoRequest tarjetaCredito,
        ISeguridadGrpcClient? seguridadGrpcClient,
        ILogger<T>? logger,
        CancellationToken cancellationToken)
    {
        if (seguridadGrpcClient == null || logger == null)
            return tarjetaCredito.Ultimos4Digitos ?? string.Empty;

        try
        {
            var ultimos4Digitos = await MetodoPagoDesencriptacionHelper.ExtraerUltimos4DigitosAsync(
                tarjetaCredito,
                null,
                seguridadGrpcClient,
                logger,
                cancellationToken);
            return ultimos4Digitos.Tarjeta ?? tarjetaCredito.Ultimos4Digitos ?? string.Empty;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex,
                "No se pudo desencriptar el número de tarjeta para extraer los últimos 4 dígitos. " +
                "Se usará el valor proporcionado tal cual.");
            return tarjetaCredito.Ultimos4Digitos ?? string.Empty;
        }
    }

    /// <summary>
    /// Intenta desencriptar los últimos 4 dígitos de una cuenta bancaria, usando el valor proporcionado como fallback
    /// </summary>
    private static async Task<string> IntentarDesencriptarUltimos4DigitosCuentaAsync<T>(
        TransferenciaBancariaRequest transferenciaBancaria,
        ISeguridadGrpcClient? seguridadGrpcClient,
        ILogger<T>? logger,
        CancellationToken cancellationToken)
    {
        if (seguridadGrpcClient == null || logger == null)
            return transferenciaBancaria.Ultimos4Digitos ?? string.Empty;

        try
        {
            var ultimos4Digitos = await MetodoPagoDesencriptacionHelper.ExtraerUltimos4DigitosAsync(
                null,
                transferenciaBancaria,
                seguridadGrpcClient,
                logger,
                cancellationToken);
            return ultimos4Digitos.Cuenta ?? transferenciaBancaria.Ultimos4Digitos ?? string.Empty;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex,
                "No se pudo desencriptar el número de cuenta para extraer los últimos 4 dígitos. " +
                "Se usará el valor proporcionado tal cual.");
            return transferenciaBancaria.Ultimos4Digitos ?? string.Empty;
        }
    }
}
