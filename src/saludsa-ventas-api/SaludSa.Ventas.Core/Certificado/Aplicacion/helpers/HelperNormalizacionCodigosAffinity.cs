using System;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.helpers;

/// <summary>
/// Helper compartido para normalizar códigos de catálogos a códigos de Affinity.
/// Reduce duplicidad entre múltiples servicios y casos de uso.
/// </summary>
public static class HelperNormalizacionCodigosAffinity
{
    /// <summary>
    /// Normaliza código de género desde IdCatGenero a código de Affinity
    /// </summary>
    public static string NormalizarCodigoGenero(string? idCatGenero)
    {
        if (string.IsNullOrWhiteSpace(idCatGenero))
        {
            return ValoresGenero.Masculino;
        }

        // Si es un GUID, lanzar excepción (debe convertirse primero)
        if (Guid.TryParse(idCatGenero, out var guidGenero))
        {
            throw new InvalidOperationException(
                $"NormalizarCodigoGenero NO debe recibir un GUID. " +
                $"GUID recibido: {guidGenero}.");
        }

        // Normalizar a mayúsculas para comparación
        var codigoNormalizado = idCatGenero.Trim().ToUpperInvariant();

        // Mapeo de códigos de género a códigos de Affinity
        if (codigoNormalizado == "M" || codigoNormalizado == ValoresGenero.Masculino)
        {
            return ValoresGenero.Masculino;
        }
        
        if (codigoNormalizado == "F" || codigoNormalizado == ValoresGenero.Femenino)
        {
            return ValoresGenero.Femenino;
        }

        // Valor por defecto
        return ValoresGenero.Masculino;
    }

    /// <summary>
    /// Normaliza código de provincia desde IdCatProvincia a código de Affinity
    /// </summary>
    public static string NormalizarCodigoProvincia(string? idCatProvincia)
    {
        if (string.IsNullOrWhiteSpace(idCatProvincia))
        {
            return CodigosProvincia.Pic; // Valor por defecto: Pichincha
        }

        var codigoNormalizado = idCatProvincia.Trim().ToUpperInvariant();

        // Si es "NO_APLICA", usar valor por defecto
        if (codigoNormalizado == ValoresConstantes.NoAplica)
        {
            return CodigosProvincia.Pic;
        }

        // Si viene como "PICH", convertir a código corto "PIC"
        if (codigoNormalizado == CodigosProvincia.Pich)
        {
            return CodigosProvincia.Pic;
        }

        // Si viene como nombre completo "PICHINCHA", convertir a código corto "PIC"
        if (codigoNormalizado == CodigosProvincia.Pichincha)
        {
            return CodigosProvincia.Pic;
        }

        // Si ya viene como código válido (PIC, etc.) o es numérico, retornar tal cual
        return codigoNormalizado;
    }

    /// <summary>
    /// Prepara y normaliza los datos de género desde un cliente con IdCatGenero
    /// </summary>
    public static string PrepararDatosGenero(string? idCatGenero)
    {
        if (string.IsNullOrWhiteSpace(idCatGenero))
        {
            return ValoresGenero.Masculino;
        }

        // Si es un GUID, retornar tal cual (se convertirá después)
        if (Guid.TryParse(idCatGenero, out _))
        {
            return idCatGenero;
        }

        return NormalizarCodigoGenero(idCatGenero);
    }

    /// <summary>
    /// Aplica validaciones y fallbacks para códigos de ubicación
    /// </summary>
    public static void AplicarValidacionesYFallbacksUbicacion(ref string codigoProvincia, ref string codigoCiudad)
    {
        // Validación y fallback para Pichincha
        if (codigoProvincia == CodigosProvincia.Pic && 
            (string.IsNullOrWhiteSpace(codigoCiudad) || 
             codigoCiudad.Equals(ValoresConstantes.NoAplica, StringComparison.OrdinalIgnoreCase)))
        {
            codigoCiudad = "QUITO";
        }
        
        if (string.IsNullOrWhiteSpace(codigoCiudad))
        {
            throw new InvalidOperationException("No se puede registrar: la ciudad del interviniente es requerida");
        }
    }

    /// <summary>
    /// Procesa un código de Affinity: si es número lo retorna, si no aplica la función de normalización
    /// </summary>
    public static string ProcesarCodigoAffinity(string codigoAffinity, Func<string, string> normalizar)
    {
        return int.TryParse(codigoAffinity, out _) 
            ? codigoAffinity 
            : normalizar(codigoAffinity);
    }
}
