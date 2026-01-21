using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;

/// <summary>
/// Helper compartido para deserializar información de métodos de pago
/// Utilizado por ObtenerMetodosPagoPorCedulaCasoDeUso y ConsultarMetodosPagoClienteCasoDeUso
/// </summary>
public static class MetodoPagoDeserializacionHelper
{
    private const string PROPOSITO_DATOS_FINANCIEROS = "SaludSa.DatosFinancieros";

    /// <summary>
    /// Deserializa la información del método de pago a DTOs
    /// </summary>
    public static async Task<(TarjetaCreditoClienteDto?, TransferenciaBancariaClienteDto?)> DeserializarInformacionMetodoPagoAsync<T>(
        MetodoPagoCliente metodoPago,
        ISeguridadGrpcClient seguridadGrpcClient,
        ILogger<T> logger,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(metodoPago.InformacionMetodoPago))
        {
            return (null, null);
        }

        try
        {
            var tarjetaInfo = JsonSerializer.Deserialize<JsonElement>(metodoPago.InformacionMetodoPago);
            if (tarjetaInfo.TryGetProperty("NumeroTarjeta", out _))
            {
                var tarjetaCredito = await DeserializarTarjetaCreditoAsync(
                    metodoPago.InformacionMetodoPago, seguridadGrpcClient, logger, cancellationToken);
                return (tarjetaCredito, null);
            }

            if (tarjetaInfo.TryGetProperty("NombreBanco", out _))
            {
                var transferenciaBancaria = await DeserializarTransferenciaBancariaAsync(
                    metodoPago.InformacionMetodoPago, seguridadGrpcClient, logger, cancellationToken);
                return (null, transferenciaBancaria);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Error al deserializar información de método de pago {IdMetodoPago}", metodoPago.IdMetodosPago);
        }

        return (null, null);
    }

    /// <summary>
    /// Deserializa información de tarjeta de crédito
    /// </summary>
    private static async Task<TarjetaCreditoClienteDto> DeserializarTarjetaCreditoAsync<T>(
        string informacionMetodoPago,
        ISeguridadGrpcClient seguridadGrpcClient,
        ILogger<T> logger,
        CancellationToken cancellationToken)
    {
        var tarjetaData = JsonSerializer.Deserialize<JsonElement>(informacionMetodoPago);
        var numeroTarjetaCifrado = tarjetaData.GetProperty("NumeroTarjeta").GetString() ?? string.Empty;

        var ultimos4 = tarjetaData.TryGetProperty("Ultimos4Digitos", out var ultimos4Prop)
            ? ultimos4Prop.GetString() ?? string.Empty
            : string.Empty;

        if (string.IsNullOrEmpty(ultimos4) && !string.IsNullOrEmpty(numeroTarjetaCifrado))
        {
            ultimos4 = await ExtraerUltimos4DigitosDesdeNumeroCifradoAsync(
                numeroTarjetaCifrado, seguridadGrpcClient, logger, cancellationToken);
        }

        return new TarjetaCreditoClienteDto
        {
            NumeroTarjeta = numeroTarjetaCifrado,
            TitularTarjeta = tarjetaData.GetProperty("TitularTarjeta").GetString() ?? string.Empty,
            FechaExpiracion = tarjetaData.GetProperty("FechaExpiracion").GetString() ?? string.Empty,
            TipoTarjeta = tarjetaData.GetProperty("TipoTarjeta").GetString() ?? string.Empty,
            Ultimos4Digitos = ultimos4
        };
    }

    /// <summary>
    /// Deserializa información de transferencia bancaria
    /// </summary>
    private static async Task<TransferenciaBancariaClienteDto> DeserializarTransferenciaBancariaAsync<T>(
        string informacionMetodoPago,
        ISeguridadGrpcClient seguridadGrpcClient,
        ILogger<T> logger,
        CancellationToken cancellationToken)
    {
        var transferenciaData = JsonSerializer.Deserialize<JsonElement>(informacionMetodoPago);
        var numeroCuentaCifrado = transferenciaData.GetProperty("NumeroCuenta").GetString() ?? string.Empty;

        var ultimos4Cuenta = transferenciaData.TryGetProperty("Ultimos4Digitos", out var ultimos4CuentaProp)
            ? ultimos4CuentaProp.GetString() ?? string.Empty
            : string.Empty;

        if (string.IsNullOrEmpty(ultimos4Cuenta) && !string.IsNullOrEmpty(numeroCuentaCifrado))
        {
            ultimos4Cuenta = await ExtraerUltimos4DigitosDesdeNumeroCifradoAsync(
                numeroCuentaCifrado, seguridadGrpcClient, logger, cancellationToken);
        }

        return new TransferenciaBancariaClienteDto
        {
            NombreBanco = transferenciaData.GetProperty("NombreBanco").GetString() ?? string.Empty,
            NumeroCuenta = numeroCuentaCifrado,
            TipoCuenta = transferenciaData.GetProperty("TipoCuenta").GetString() ?? string.Empty,
            Ultimos4Digitos = ultimos4Cuenta
        };
    }

    /// <summary>
    /// Extrae los últimos 4 dígitos de un número cifrado con Data Protection
    /// </summary>
    private static async Task<string> ExtraerUltimos4DigitosDesdeNumeroCifradoAsync<T>(
        string numeroCifrado,
        ISeguridadGrpcClient seguridadGrpcClient,
        ILogger<T> logger,
        CancellationToken cancellationToken)
    {
        try
        {
            // Descifrar el número usando Data Protection
            var numeroPlano = await seguridadGrpcClient.DesencriptarAsync(
                numeroCifrado, PROPOSITO_DATOS_FINANCIEROS, cancellationToken);

            // Extraer los últimos 4 dígitos
            return MetodoPagoJsonHelper.ExtraerUltimos4Digitos(numeroPlano);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo descifrar el número para extraer los últimos 4 dígitos");
            return string.Empty;
        }
    }
}
