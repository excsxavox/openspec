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
    /// <returns>JSON string con la información del método de pago</returns>
    public static string SerializarInformacionMetodoPago(
        TarjetaCreditoRequest? tarjetaCredito,
        TransferenciaBancariaRequest? transferenciaBancaria)
    {
        if (tarjetaCredito != null)
        {
            var tarjetaInfo = new
            {
                NumeroTarjeta = tarjetaCredito.NumeroTarjeta,
                TitularTarjeta = tarjetaCredito.TitularTarjeta,
                FechaExpiracion = tarjetaCredito.FechaExpiracion,
                TipoTarjeta = tarjetaCredito.TipoTarjeta
            };
            return JsonSerializer.Serialize(tarjetaInfo);
        }
        
        if (transferenciaBancaria != null)
        {
            var transferenciaInfo = new
            {
                NombreBanco = transferenciaBancaria.NombreBanco,
                NumeroCuenta = transferenciaBancaria.NumeroCuenta,
                TipoCuenta = transferenciaBancaria.TipoCuenta
            };
            return JsonSerializer.Serialize(transferenciaInfo);
        }

        return string.Empty;
    }
}
