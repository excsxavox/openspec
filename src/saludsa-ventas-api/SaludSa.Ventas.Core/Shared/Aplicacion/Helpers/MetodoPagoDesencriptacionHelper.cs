using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;

/// <summary>
/// Helper compartido para extraer los últimos 4 dígitos de métodos de pago usando RSA
/// Utilizado por AgregarMetodoPagoClienteCasoDeUso y ActualizarMetodoPagoClienteCasoDeUso
/// </summary>
public static class MetodoPagoDesencriptacionHelper
{
    /// <summary>
    /// Extrae los últimos 4 dígitos de tarjeta y cuenta desencriptando si es necesario
    /// </summary>
    public static async Task<(string? Tarjeta, string? Cuenta)> ExtraerUltimos4DigitosAsync<T>(
        TarjetaCreditoRequest? tarjetaCredito,
        TransferenciaBancariaRequest? transferenciaBancaria,
        ISeguridadGrpcClient seguridadGrpcClient,
        ILogger<T> logger,
        CancellationToken cancellationToken)
    {
        string? ultimos4DigitosTarjeta = null;
        string? ultimos4DigitosCuenta = null;

        if (tarjetaCredito != null && !string.IsNullOrWhiteSpace(tarjetaCredito.NumeroTarjeta))
        {
            ultimos4DigitosTarjeta = await ExtraerUltimos4DigitosTarjetaAsync(
                tarjetaCredito.NumeroTarjeta, seguridadGrpcClient, logger, cancellationToken);
        }

        if (transferenciaBancaria != null && !string.IsNullOrWhiteSpace(transferenciaBancaria.NumeroCuenta))
        {
            ultimos4DigitosCuenta = await ExtraerUltimos4DigitosCuentaAsync(
                transferenciaBancaria.NumeroCuenta, seguridadGrpcClient, logger, cancellationToken);
        }

        return (ultimos4DigitosTarjeta, ultimos4DigitosCuenta);
    }

    /// <summary>
    /// Extrae los últimos 4 dígitos de una tarjeta de crédito
    /// </summary>
    private static async Task<string?> ExtraerUltimos4DigitosTarjetaAsync<T>(
        string numeroTarjeta,
        ISeguridadGrpcClient seguridadGrpcClient,
        ILogger<T> logger,
        CancellationToken cancellationToken)
    {
        try
        {
            // Desencriptar el número de tarjeta cifrado con RSA
            var numeroPlano = await seguridadGrpcClient.DesencriptarRSAAsync(
                numeroTarjeta, cancellationToken);
            
            // Extraer los últimos 4 dígitos del número desencriptado
            return MetodoPagoJsonHelper.ExtraerUltimos4Digitos(numeroPlano);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, 
                "No se pudo desencriptar el número de tarjeta para extraer los últimos 4 dígitos. " +
                "Se intentará extraer del número cifrado directamente.");
            // Si falla la desencriptación, intentar extraer del número cifrado (puede no funcionar correctamente)
            return MetodoPagoJsonHelper.ExtraerUltimos4Digitos(numeroTarjeta);
        }
    }

    /// <summary>
    /// Extrae los últimos 4 dígitos de una cuenta bancaria
    /// </summary>
    private static async Task<string?> ExtraerUltimos4DigitosCuentaAsync<T>(
        string numeroCuenta,
        ISeguridadGrpcClient seguridadGrpcClient,
        ILogger<T> logger,
        CancellationToken cancellationToken)
    {
        try
        {
            // Desencriptar el número de cuenta cifrado con RSA
            var numeroPlano = await seguridadGrpcClient.DesencriptarRSAAsync(
                numeroCuenta, cancellationToken);
            
            // Extraer los últimos 4 dígitos del número desencriptado
            return MetodoPagoJsonHelper.ExtraerUltimos4Digitos(numeroPlano);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, 
                "No se pudo desencriptar el número de cuenta para extraer los últimos 4 dígitos. " +
                "Se intentará extraer del número cifrado directamente.");
            // Si falla la desencriptación, intentar extraer del número cifrado (puede no funcionar correctamente)
            return MetodoPagoJsonHelper.ExtraerUltimos4Digitos(numeroCuenta);
        }
    }
}
