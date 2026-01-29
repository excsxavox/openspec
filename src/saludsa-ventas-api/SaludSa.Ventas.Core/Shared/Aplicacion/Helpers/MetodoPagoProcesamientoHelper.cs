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
public static class MetodoPagoProcesamientoHelper
{
    /// <summary>
    /// Verifica si un string parece estar encriptado (Base64) en lugar de ser los últimos 4 dígitos sin encriptar
    /// </summary>
    private static bool PareceEncriptado(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return false;

        // Si es exactamente 4 dígitos, no está encriptado
        if (Regex.IsMatch(valor, @"^\d{4}$"))
            return false;

        // Si contiene caracteres Base64 típicos y tiene más de 4 caracteres, probablemente está encriptado
        if (valor.Length > 4 && Regex.IsMatch(valor, @"^[A-Za-z0-9+/=]+$"))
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
        // Verificar si están presentes y si están encriptados
        string? ultimos4DigitosTarjeta = null;
        string? ultimos4DigitosCuenta = null;

        if (tarjetaCredito != null)
        {
            if (string.IsNullOrWhiteSpace(tarjetaCredito.Ultimos4Digitos))
            {
                // Si no vienen los últimos 4 dígitos, desencriptar el número de tarjeta para extraerlos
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
            else if (PareceEncriptado(tarjetaCredito.Ultimos4Digitos))
            {
                // Si los últimos 4 dígitos parecen estar encriptados, desencriptar el número de tarjeta para extraerlos
                if (seguridadGrpcClient != null && logger != null)
                {
                    try
                    {
                        var ultimos4Digitos = await MetodoPagoDesencriptacionHelper.ExtraerUltimos4DigitosAsync(
                            tarjetaCredito,
                            null,
                            seguridadGrpcClient,
                            logger,
                            cancellationToken);
                        ultimos4DigitosTarjeta = ultimos4Digitos.Tarjeta;
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(ex, 
                            "No se pudo desencriptar el número de tarjeta para extraer los últimos 4 dígitos. " +
                            "Se usará el valor proporcionado tal cual.");
                        // Si falla la desencriptación, usar el valor proporcionado (aunque esté encriptado)
                        ultimos4DigitosTarjeta = tarjetaCredito.Ultimos4Digitos;
                    }
                }
                else
                {
                    // Si no hay cliente de seguridad disponible, usar el valor proporcionado
                    ultimos4DigitosTarjeta = tarjetaCredito.Ultimos4Digitos;
                }
            }
            else
            {
                // Los últimos 4 dígitos vienen sin encriptar (4 dígitos)
                ultimos4DigitosTarjeta = tarjetaCredito.Ultimos4Digitos;
            }
        }

        if (transferenciaBancaria != null)
        {
            if (string.IsNullOrWhiteSpace(transferenciaBancaria.Ultimos4Digitos))
            {
                // Si no vienen los últimos 4 dígitos, desencriptar el número de cuenta para extraerlos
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
            else if (PareceEncriptado(transferenciaBancaria.Ultimos4Digitos))
            {
                // Si los últimos 4 dígitos parecen estar encriptados, desencriptar el número de cuenta para extraerlos
                if (seguridadGrpcClient != null && logger != null)
                {
                    try
                    {
                        var ultimos4Digitos = await MetodoPagoDesencriptacionHelper.ExtraerUltimos4DigitosAsync(
                            null,
                            transferenciaBancaria,
                            seguridadGrpcClient,
                            logger,
                            cancellationToken);
                        ultimos4DigitosCuenta = ultimos4Digitos.Cuenta;
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(ex, 
                            "No se pudo desencriptar el número de cuenta para extraer los últimos 4 dígitos. " +
                            "Se usará el valor proporcionado tal cual.");
                        // Si falla la desencriptación, usar el valor proporcionado (aunque esté encriptado)
                        ultimos4DigitosCuenta = transferenciaBancaria.Ultimos4Digitos;
                    }
                }
                else
                {
                    // Si no hay cliente de seguridad disponible, usar el valor proporcionado
                    ultimos4DigitosCuenta = transferenciaBancaria.Ultimos4Digitos;
                }
            }
            else
            {
                // Los últimos 4 dígitos vienen sin encriptar (4 dígitos)
                ultimos4DigitosCuenta = transferenciaBancaria.Ultimos4Digitos;
            }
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
