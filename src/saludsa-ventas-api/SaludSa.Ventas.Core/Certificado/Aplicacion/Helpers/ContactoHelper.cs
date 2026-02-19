using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper compartido para operaciones comunes con Contacto
/// Elimina duplicación de código entre servicios
/// </summary>
public static class ContactoHelper
{
    /// <summary>
    /// Construye el nombre completo desde un contacto combinando nombres y apellidos
    /// </summary>
    /// <param name="contacto">El contacto del cual obtener el nombre completo</param>
    /// <returns>Nombre completo o null si no hay nombres ni apellidos</returns>
    public static string? ConstruirNombreCompletoDesdeContacto(Contacto contacto)
    {
        if (contacto == null)
        {
            return null;
        }

        var partesNombre = new List<string>();
        
        if (!string.IsNullOrWhiteSpace(contacto.Nombres))
        {
            partesNombre.Add(contacto.Nombres);
        }
        
        if (!string.IsNullOrWhiteSpace(contacto.Apellidos))
        {
            partesNombre.Add(contacto.Apellidos);
        }

        return partesNombre.Count > 0 ? string.Join(" ", partesNombre) : null;
    }
}
