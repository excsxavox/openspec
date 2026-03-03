using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para mapear contactos del dominio a DTOs y formatear teléfonos en el flujo de información del cliente.
/// </summary>
public static class InfoClienteContactoMapeoHelper
{
    /// <summary>
    /// Mapea datos de contacto del dominio a DTO.
    /// </summary>
    public static DatosContactoDto MapearDatosContacto(InfoClienteDominio info)
    {
        var contactos = new List<ContactoInfoDto>();

        foreach (var contacto in info.Contactos)
        {
            if (!string.IsNullOrWhiteSpace(contacto.Telefono))
            {
                contactos.Add(new ContactoInfoDto
                {
                    Id = contacto.IdContacto.ToString(),
                    TipoContacto = MapearTipoContacto(contacto.IdCatTipoContacto),
                    TipoTelefono = DeterminarTipoTelefono(contacto.Telefono),
                    Numero = FormatearTelefono(contacto.Telefono)
                });
            }

            if (!string.IsNullOrWhiteSpace(contacto.Telefono2))
            {
                contactos.Add(new ContactoInfoDto
                {
                    Id = $"{contacto.IdContacto}-2",
                    TipoContacto = MapearTipoContacto(contacto.IdCatTipoContacto),
                    TipoTelefono = DeterminarTipoTelefono(contacto.Telefono2),
                    Numero = FormatearTelefono(contacto.Telefono2)
                });
            }

            if (!string.IsNullOrWhiteSpace(contacto.Telefono3))
            {
                contactos.Add(new ContactoInfoDto
                {
                    Id = $"{contacto.IdContacto}-3",
                    TipoContacto = MapearTipoContacto(contacto.IdCatTipoContacto),
                    TipoTelefono = DeterminarTipoTelefono(contacto.Telefono3),
                    Numero = FormatearTelefono(contacto.Telefono3)
                });
            }
        }

        return new DatosContactoDto
        {
            Contactos = contactos
        };
    }

    /// <summary>
    /// Mapea el código del catálogo de tipo de contacto a texto legible.
    /// </summary>
    public static string MapearTipoContacto(string idCatTipoContacto)
    {
        if (string.IsNullOrWhiteSpace(idCatTipoContacto))
        {
            return "titular";
        }

        var tipoUpper = idCatTipoContacto.ToUpperInvariant();
        if (tipoUpper.Contains("TITULAR"))
        {
            return "titular";
        }

        if (tipoUpper.Contains("CONYUGE") || tipoUpper.Contains("CÓNYUGE") || tipoUpper.Contains("CONYUGUE"))
        {
            return "conyuge";
        }

        return "otro";
    }

    /// <summary>
    /// Determina el tipo de teléfono basándose en el número (códigos de área Ecuador).
    /// </summary>
    public static string DeterminarTipoTelefono(string telefono)
    {
        if (string.IsNullOrWhiteSpace(telefono))
        {
            return "01-celular";
        }

        var numeroLimpio = telefono.Replace(" ", string.Empty)
            .Replace("-", string.Empty)
            .Replace("(", string.Empty)
            .Replace(")", string.Empty)
            .Replace("+", string.Empty);

        if (numeroLimpio.StartsWith("593"))
        {
            numeroLimpio = numeroLimpio.Substring(3);
        }

        if (numeroLimpio.Length == 9 && (numeroLimpio.StartsWith("09") || numeroLimpio.StartsWith('9')))
        {
            return "01-celular";
        }

        if (numeroLimpio.StartsWith("02"))
        {
            return "02-pichincha";
        }

        if (numeroLimpio.StartsWith("03"))
        {
            return "03-azuay";
        }

        if (numeroLimpio.StartsWith("04"))
        {
            return "04-guayas";
        }

        return "05-otros";
    }

    /// <summary>
    /// Formatea el teléfono para mostrar.
    /// </summary>
    public static string FormatearTelefono(string telefono)
    {
        if (string.IsNullOrWhiteSpace(telefono))
        {
            return string.Empty;
        }

        if (telefono.Contains(' ') || telefono.Contains('-'))
        {
            return telefono.Trim();
        }

        var numeroLimpio = telefono.Replace("+", string.Empty).Replace("593", string.Empty).Trim();
        if (numeroLimpio.Length == 9)
        {
            return $"{numeroLimpio.Substring(0, 3)} {numeroLimpio.Substring(3, 3)} {numeroLimpio.Substring(6)}";
        }

        return telefono;
    }
}
