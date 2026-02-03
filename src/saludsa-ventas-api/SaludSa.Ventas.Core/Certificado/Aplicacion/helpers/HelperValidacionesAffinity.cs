using System;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper compartido para validaciones relacionadas con Affinity.
/// Reduce duplicidad entre múltiples servicios y casos de uso.
/// </summary>
public static class HelperValidacionesAffinity
{
    /// <summary>
    /// Valida que la conversión de código a ID de Affinity haya sido exitosa
    /// </summary>
    public static void ValidarConversionExitosa(int? idNullable, string codigo, string tipo)
    {
        if (!idNullable.HasValue)
        {
            throw new InvalidOperationException(
                $"No se pudo convertir el código de {tipo} '{codigo}' a ID de Affinity. " +
                $"El servicio de catálogos puede no estar disponible o el código no existe en el catálogo.");
        }
    }

    /// <summary>
    /// Valida que los IDs de provincia y ciudad sean GUIDs válidos
    /// </summary>
    public static void ValidarIdsProvinciaYCiudad(Guid? idProvincia, Guid? idCiudad)
    {
        if (!idProvincia.HasValue)
        {
            throw new InvalidOperationException(
                "El IdCatProvincia del titular no es un GUID válido: 'null'. " +
                "Se espera un GUID para buscar en CatalogoDetalles.");
        }

        if (!idCiudad.HasValue)
        {
            throw new InvalidOperationException(
                "El IdCatCiudad del titular no es un GUID válido: 'null'. " +
                "Se espera un GUID para buscar en CatalogoDetalles.");
        }
    }

    /// <summary>
    /// Valida que los datos requeridos para registrar una persona estén presentes
    /// </summary>
    public static void ValidarDatosRequeridosPersona(DateTime? fechaNacimiento)
    {
        if (!fechaNacimiento.HasValue)
        {
            throw new InvalidOperationException("No se puede registrar persona: la fecha de nacimiento es requerida");
        }
    }
}
