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
    /// Opciones de serialización JSON reutilizables para métodos de pago
    /// Cacheadas para evitar crear nuevas instancias en cada serialización
    /// </summary>
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = null, // Mantener PascalCase para propiedades específicas
        WriteIndented = false
    };

    /// <summary>
    /// Serializa la información específica del método de pago a JSON con formato estructurado
    /// </summary>
    /// <param name="tarjetaCredito">Datos de tarjeta de crédito (opcional)</param>
    /// <param name="transferenciaBancaria">Datos de transferencia bancaria (opcional)</param>
    /// <param name="idCatTipoMetodoPago">Código del tipo de método de pago (ej: "TARJETA_CREDITO", "TRANSFERENCIA_BANCARIA")</param>
    /// <param name="ultimos4DigitosTarjeta">Últimos 4 dígitos de la tarjeta sin cifrar (opcional, requerido para tarjetas)</param>
    /// <param name="ultimos4DigitosCuenta">Últimos 4 dígitos de la cuenta sin cifrar (opcional, requerido para transferencias)</param>
    /// <returns>JSON string con la información del método de pago en formato estructurado</returns>
    public static string SerializarInformacionMetodoPago(
        TarjetaCreditoRequest? tarjetaCredito,
        TransferenciaBancariaRequest? transferenciaBancaria,
        string? idCatTipoMetodoPago = null,
        string? ultimos4DigitosTarjeta = null,
        string? ultimos4DigitosCuenta = null)
    {
        if (tarjetaCredito != null)
        {
            // Extraer últimos 4 dígitos si no se proporcionaron
            var ultimos4 = ultimos4DigitosTarjeta ?? ExtraerUltimos4Digitos(tarjetaCredito.NumeroTarjeta);
            
            // Mapear IdCatTipoMetodoPago a idTipoPago numérico
            // Por ahora, usar un mapeo simple. Si necesitas otro mapeo, ajusta aquí.
            var idTipoPago = MapearIdTipoPago(idCatTipoMetodoPago);
            
            // El número de tarjeta ya viene encriptado con RSA desde el frontend
            var estructura = new
            {
                meta = new
                {
                    version = "1.0",
                    source = "nexsa-api",
                    encryption = new
                    {
                        enabled = true,
                        algorithm = "AES-256-GCM"
                    }
                },
                payload = new
                {
                    NumeroTarjeta = tarjetaCredito.NumeroTarjeta, // Ya viene encriptado
                    TipoTarjeta = tarjetaCredito.TipoTarjeta,
                    idTipoPago = idTipoPago,
                    Ultimos4Digitos = ultimos4
                }
            };
            
            return JsonSerializer.Serialize(estructura, JsonOptions);
        }
        
        if (transferenciaBancaria != null)
        {
            // Prioridad: 1) Ultimos4Digitos del request, 2) parámetro ultimos4DigitosCuenta, 3) extraer del número (no recomendado si está encriptado)
            var ultimos4 = !string.IsNullOrWhiteSpace(transferenciaBancaria.Ultimos4Digitos) 
                ? transferenciaBancaria.Ultimos4Digitos 
                : (ultimos4DigitosCuenta ?? ExtraerUltimos4Digitos(transferenciaBancaria.NumeroCuenta));
            
            // Mapear IdCatTipoMetodoPago a idTipoPago numérico
            var idTipoPago = MapearIdTipoPago(idCatTipoMetodoPago);
            
            // El número de cuenta ya viene encriptado con RSA desde el frontend
            var estructura = new
            {
                meta = new
                {
                    version = "1.0",
                    source = "nexsa-api",
                    encryption = new
                    {
                        enabled = true,
                        algorithm = "AES-256-GCM"
                    }
                },
                payload = new
                {
                    NumeroCuenta = transferenciaBancaria.NumeroCuenta, // Ya viene encriptado
                    NombreBanco = transferenciaBancaria.NombreBanco,
                    TipoCuenta = transferenciaBancaria.TipoCuenta,
                    idTipoPago = idTipoPago,
                    Ultimos4Digitos = ultimos4
                }
            };
            
            return JsonSerializer.Serialize(estructura, JsonOptions);
        }

        return string.Empty;
    }
    
    /// <summary>
    /// Mapea el código del catálogo de tipo de método de pago a un ID numérico
    /// </summary>
    private static int MapearIdTipoPago(string? idCatTipoMetodoPago)
    {
        if (string.IsNullOrWhiteSpace(idCatTipoMetodoPago))
            return 0;
            
        // Mapeo de códigos de catálogo a IDs numéricos
        return idCatTipoMetodoPago.ToUpperInvariant() switch
        {
            "TARJETA_CREDITO" or "TARJETA_DE_CREDITO" => 1,
            "TRANSFERENCIA_BANCARIA" or "TRANSFERENCIA" => 2,
            "EFECTIVO" => 3,
            "CHEQUE" => 4,
            _ => 0 // Valor por defecto si no se encuentra el mapeo
        };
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
