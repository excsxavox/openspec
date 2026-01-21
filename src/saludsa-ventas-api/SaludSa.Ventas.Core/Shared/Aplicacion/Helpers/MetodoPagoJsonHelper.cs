using System.Text.Json;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;

/// <summary>
/// Helper compartido para serializar información de métodos de pago a JSON
/// Utilizado tanto por MétodosPago de Ventas como de Clientes
/// </summary>
public static class MetodoPagoJsonHelper
{
    /// <summary>
    /// Serializa la información específica del método de pago a JSON
    /// </summary>
    /// <param name="tarjetaCredito">Datos de tarjeta de crédito (opcional)</param>
    /// <param name="transferenciaBancaria">Datos de transferencia bancaria (opcional)</param>
    /// <param name="ultimos4DigitosTarjeta">Últimos 4 dígitos de la tarjeta sin cifrar (opcional, requerido para tarjetas)</param>
    /// <param name="ultimos4DigitosCuenta">Últimos 4 dígitos de la cuenta sin cifrar (opcional, requerido para transferencias)</param>
    /// <returns>JSON string con la información del método de pago</returns>
    public static string SerializarInformacionMetodoPago(
        TarjetaCreditoRequest? tarjetaCredito,
        TransferenciaBancariaRequest? transferenciaBancaria,
        string? ultimos4DigitosTarjeta = null,
        string? ultimos4DigitosCuenta = null)
    {
        if (tarjetaCredito != null)
        {
            // Extraer últimos 4 dígitos si no se proporcionaron
            var ultimos4 = ultimos4DigitosTarjeta ?? ExtraerUltimos4Digitos(tarjetaCredito.NumeroTarjeta);
            var tarjetaInfo = new
            {
                NumeroTarjeta = tarjetaCredito.NumeroTarjeta,
                TitularTarjeta = tarjetaCredito.TitularTarjeta,
                FechaExpiracion = tarjetaCredito.FechaExpiracion,
                TipoTarjeta = tarjetaCredito.TipoTarjeta,
                Ultimos4Digitos = ultimos4
            };
            return JsonSerializer.Serialize(tarjetaInfo);
        }
        
        if (transferenciaBancaria != null)
        {
            // Extraer últimos 4 dígitos si no se proporcionaron
            var ultimos4 = ultimos4DigitosCuenta ?? ExtraerUltimos4Digitos(transferenciaBancaria.NumeroCuenta);
            var transferenciaInfo = new
            {
                NombreBanco = transferenciaBancaria.NombreBanco,
                NumeroCuenta = transferenciaBancaria.NumeroCuenta,
                TipoCuenta = transferenciaBancaria.TipoCuenta,
                Ultimos4Digitos = ultimos4
            };
            return JsonSerializer.Serialize(transferenciaInfo);
        }

        return string.Empty;
    }

    /// <summary>
    /// Extrae los últimos 4 dígitos de un número (tarjeta o cuenta)
    /// </summary>
    /// <param name="numero">Número del que extraer los últimos 4 dígitos</param>
    /// <returns>Los últimos 4 dígitos o "0000" si no se pueden extraer</returns>
    public static string ExtraerUltimos4Digitos(string? numero)
    {
        if (string.IsNullOrWhiteSpace(numero))
            return "0000";

        // Eliminar espacios y guiones para obtener solo los números
        var soloNumeros = new string(numero.Where(char.IsDigit).ToArray());
        
        if (soloNumeros.Length >= 4)
            return soloNumeros.Substring(soloNumeros.Length - 4);
        
        return soloNumeros.PadLeft(4, '0');
    }
}
