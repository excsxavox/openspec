using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Grpc.Core;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper compartido para validaciones y conversiones comunes de códigos a IDs de Affinity
/// Elimina duplicación entre métodos de ConversionCodigosAffinityServicio
/// </summary>
public static class ConversionCodigosAffinityHelper
{
    /// <summary>
    /// Valida y normaliza un código antes de la conversión
    /// Retorna null si el código es inválido o es un GUID
    /// Retorna el ID directo si el código es un número válido
    /// </summary>
    public static int? ValidarYNormalizarCodigo(string? codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo))
        {
            return null;
        }

        // Validar que no se esté pasando un GUID directamente
        if (Guid.TryParse(codigo, out _))
        {
            return null; // Retornar null para que el código superior maneje el error
        }

        // Si es un número, podría ser directamente el ID de Affinity
        if (int.TryParse(codigo, out var idAffinityDirecto) && idAffinityDirecto > 0)
        {
            return idAffinityDirecto;
        }

        return null; // Indica que necesita búsqueda en catálogo
    }

    /// <summary>
    /// Normaliza un código para búsqueda (trim y uppercase)
    /// </summary>
    public static string NormalizarCodigoParaBusqueda(string codigo)
    {
        return codigo.Trim().ToUpperInvariant();
    }

    /// <summary>
    /// Maneja excepciones RPC comunes durante la conversión de códigos
    /// </summary>
    public static void ManejarExcepcionRpc(
        RpcException rpcEx,
        ILoggerPort logger,
        string mensajeLogging,
        Dictionary<string, string> contextoLogging)
    {
        if (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || 
            rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            logger.Warning(mensajeLogging, contextoLogging);
        }
    }

    /// <summary>
    /// Maneja excepciones JSON comunes durante la conversión de códigos
    /// </summary>
    public static void ManejarExcepcionJson(
        System.Text.Json.JsonException jsonEx,
        ILoggerPort logger,
        string mensajeError,
        Dictionary<string, string> contextoLogging)
    {
        logger.Error(mensajeError, jsonEx, contextoLogging);
    }

    /// <summary>
    /// Maneja excepciones genéricas durante la conversión de códigos
    /// </summary>
    public static void ManejarExcepcionGenerica(
        Exception ex,
        ILoggerPort logger,
        string mensajeError,
        Dictionary<string, string> contextoLogging)
    {
        logger.Error(mensajeError, ex, contextoLogging);
    }

    /// <summary>
    /// Busca un elemento por código normalizado
    /// Método genérico para eliminar duplicación entre métodos Buscar*PorCodigo
    /// </summary>
    public static int? BuscarPorCodigo(string? codeValue, string codigoNormalizado, int idAffinity)
    {
        if (string.IsNullOrWhiteSpace(codeValue))
        {
            return null;
        }

        var codeNormalizadoEncontrado = codeValue.Trim().ToUpperInvariant();
        if (codeNormalizadoEncontrado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return idAffinity;
        }
        
        return null;
    }

    /// <summary>
    /// Busca un elemento por nombre normalizado (búsqueda exacta)
    /// Método genérico para eliminar duplicación entre métodos Buscar*PorNombre
    /// </summary>
    public static int? BuscarPorNombre(string? nameValue, string codigoNormalizado, int idAffinity)
    {
        if (string.IsNullOrWhiteSpace(nameValue))
        {
            return null;
        }

        var nameNormalizado = nameValue.Trim().ToUpperInvariant();
        if (nameNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return idAffinity;
        }
        
        return null;
    }

    /// <summary>
    /// Convierte un ID de Affinity de long a int, validando el rango
    /// Método genérico para eliminar duplicación
    /// </summary>
    public static int? ConvertirIdLongAInt(long idLong)
    {
        if (idLong > int.MaxValue || idLong < int.MinValue)
        {
            return null;
        }
        return (int)idLong;
    }
}

/// <summary>
/// Helper para búsqueda de tipos de cuenta en catálogo de Affinity
/// </summary>
public static class TipoCuentaAffinityHelper
{
    /// <summary>
    /// Busca un tipo de cuenta en el catálogo por código, nombre o ID
    /// </summary>
    public static int? BuscarTipoCuentaEnCatalogo(
        object tipoCuenta,
        string codigoNormalizado)
    {
        // Usar reflexión para acceder a las propiedades sin depender de tipos específicos de Infraestructura
        var tipo = tipoCuenta.GetType();
        var accountTypeCode = tipo.GetProperty("AccountTypeCode")?.GetValue(tipoCuenta) as string;
        var accountTypeName = tipo.GetProperty("AccountTypeName")?.GetValue(tipoCuenta) as string;
        var accountTypeCategoryIdLong = (long)(tipo.GetProperty("AccountTypeCategoryId")?.GetValue(tipoCuenta) ?? 0L);
        var accountTypeIdLong = (long)(tipo.GetProperty("AccountTypeId")?.GetValue(tipoCuenta) ?? 0L);

        // Convertir long a int (los IDs de Affinity normalmente caben en int)
        if (accountTypeCategoryIdLong > int.MaxValue || accountTypeCategoryIdLong < int.MinValue)
        {
            return null;
        }

        var accountTypeCategoryId = (int)accountTypeCategoryIdLong;

        // Buscar por código (account_type_code)
        var resultadoPorCodigo = ConversionCodigosAffinityHelper.BuscarPorCodigo(
            accountTypeCode, codigoNormalizado, accountTypeCategoryId);
        if (resultadoPorCodigo.HasValue)
        {
            return resultadoPorCodigo.Value;
        }

        // Buscar por nombre (account_type_name)
        var resultadoPorNombre = ConversionCodigosAffinityHelper.BuscarPorNombre(
            accountTypeName, codigoNormalizado, accountTypeCategoryId);
        if (resultadoPorNombre.HasValue)
        {
            return resultadoPorNombre.Value;
        }

        // Buscar por account_type_id como string
        if (codigoNormalizado == accountTypeIdLong.ToString())
        {
            return accountTypeCategoryId;
        }

        return null;
    }
}
