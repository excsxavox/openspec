namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para extraer datos de ubicación en el flujo de información del cliente.
/// </summary>
public static class InfoClienteUbicacionHelper
{
    /// <summary>
    /// Extrae el ID de la ciudad desde el string de ubicación.
    /// Formato esperado: "GUID_CIUDAD, GUID_PROVINCIA - Ecuador".
    /// </summary>
    public static string? ExtraerIdCiudadDesdeUbicacion(string? ubicacion)
    {
        if (string.IsNullOrWhiteSpace(ubicacion))
        {
            return null;
        }

        var partes = ubicacion.Split(',');
        if (partes.Length > 0)
        {
            var idCiudad = partes[0].Trim();
            if (Guid.TryParse(idCiudad, out _))
            {
                return idCiudad;
            }
        }

        return null;
    }
}
