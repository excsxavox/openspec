using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para mapear contactos del dominio a DTOs y formatear teléfonos en el flujo de información del cliente.
/// </summary>
public static class InfoClienteContactoMapeoHelper
{
    private static class TipoContacto
    {
        public const string Titular = "titular";
        public const string Contratante = "contratante";
        public const string Conyuge = "conyuge";
        public const string Otro = "otro";
    }

    private static class TipoTelefono
    {
        public const string Celular = "09";
        public const string Pichincha = "02-pichincha";
        public const string Azuay = "03-azuay";
        public const string Guayas = "04-guayas";
        public const string Otros = "05-otros";
        public const string Prefijo02 = "02-";
        public const string Prefijo03 = "03-";
        public const string Prefijo04 = "04-";
    }
    /// <summary>
    /// Mapea datos de contacto del dominio a DTO. El tipo de contacto se expone según el rol del cliente: "titular" o "contratante".
    /// Cuando titular y contratante son la misma persona se usa "titular"; cuando son distintos, rol indica si los datos son del titular o del contratante.
    /// </summary>
    /// <param name="info">Información del cliente con contactos.</param>
    /// <param name="mapaTiposContacto">No se usa; se mantiene por compatibilidad de firma.</param>
    /// <param name="rol">Rol del cliente: "Contratante" → tipoContacto "contratante"; en caso contrario "titular".</param>
    public static DatosContactoDto MapearDatosContacto(
        InfoClienteDominio info,
        IReadOnlyDictionary<string, string>? mapaTiposContacto = null,
        string? rol = null)
    {
        var tipoContactoFicha = ResolverTipoContactoDesdeRol(rol);
        var contactos = new List<ContactoInfoDto>();

        foreach (var contacto in info.Contactos)
        {
            if (!string.IsNullOrWhiteSpace(contacto.Telefono))
            {
                var tipoTel = DeterminarTipoTelefono(contacto.Telefono);
                contactos.Add(new ContactoInfoDto
                {
                    Id = contacto.IdContacto.ToString(),
                    TipoContacto = tipoContactoFicha,
                    TipoTelefono = tipoTel,
                    Numero = FormatearTelefono(contacto.Telefono, tipoTel)
                });
            }

            if (!string.IsNullOrWhiteSpace(contacto.Telefono2))
            {
                var tipoTel = DeterminarTipoTelefono(contacto.Telefono2);
                contactos.Add(new ContactoInfoDto
                {
                    Id = $"{contacto.IdContacto}-2",
                    TipoContacto = tipoContactoFicha,
                    TipoTelefono = tipoTel,
                    Numero = FormatearTelefono(contacto.Telefono2, tipoTel)
                });
            }

            if (!string.IsNullOrWhiteSpace(contacto.Telefono3))
            {
                var tipoTel = DeterminarTipoTelefono(contacto.Telefono3);
                contactos.Add(new ContactoInfoDto
                {
                    Id = $"{contacto.IdContacto}-3",
                    TipoContacto = tipoContactoFicha,
                    TipoTelefono = tipoTel,
                    Numero = FormatearTelefono(contacto.Telefono3, tipoTel)
                });
            }
        }

        return new DatosContactoDto
        {
            Contactos = contactos
        };
    }

    /// <summary>
    /// Mapea una lista de contactos de dominio a DTOs con un tipo de contacto fijo (ej. "titular" o "contratante").
    /// Se usa cuando titular y contratante son distintos y se combinan los contactos de ambos en una sola lista.
    /// </summary>
    /// <param name="contactosInfo">Lista de contactos del dominio (desde tabla Contactos o fallback Interviniente/Cliente).</param>
    /// <param name="tipoContacto">Tipo de contacto a asignar a todos los ítems: "titular" o "contratante".</param>
    /// <returns>Lista de DTOs de contacto con el tipo indicado.</returns>
    public static List<ContactoInfoDto> MapearContactosConTipo(
        IReadOnlyList<ContactoInfoDominio> contactosInfo,
        string tipoContacto)
    {
        var contactos = new List<ContactoInfoDto>();

        foreach (var contacto in contactosInfo)
        {
            if (!string.IsNullOrWhiteSpace(contacto.Telefono))
            {
                var tipoTel = DeterminarTipoTelefono(contacto.Telefono);
                contactos.Add(new ContactoInfoDto
                {
                    Id = contacto.IdContacto.ToString(),
                    TipoContacto = tipoContacto,
                    TipoTelefono = tipoTel,
                    Numero = FormatearTelefono(contacto.Telefono, tipoTel)
                });
            }

            if (!string.IsNullOrWhiteSpace(contacto.Telefono2))
            {
                var tipoTel = DeterminarTipoTelefono(contacto.Telefono2);
                contactos.Add(new ContactoInfoDto
                {
                    Id = $"{contacto.IdContacto}-2",
                    TipoContacto = tipoContacto,
                    TipoTelefono = tipoTel,
                    Numero = FormatearTelefono(contacto.Telefono2, tipoTel)
                });
            }

            if (!string.IsNullOrWhiteSpace(contacto.Telefono3))
            {
                var tipoTel = DeterminarTipoTelefono(contacto.Telefono3);
                contactos.Add(new ContactoInfoDto
                {
                    Id = $"{contacto.IdContacto}-3",
                    TipoContacto = tipoContacto,
                    TipoTelefono = tipoTel,
                    Numero = FormatearTelefono(contacto.Telefono3, tipoTel)
                });
            }
        }

        return contactos;
    }

    /// <summary>
    /// Resuelve el tipo de contacto para la ficha según el rol: "Contratante" → "contratante"; en caso contrario "titular".
    /// </summary>
    public static string ResolverTipoContactoDesdeRol(string? rol)
    {
        if (string.IsNullOrWhiteSpace(rol))
        {
            return TipoContacto.Titular;
        }

        return rol.Trim().Equals("Contratante", StringComparison.OrdinalIgnoreCase) ? TipoContacto.Contratante : TipoContacto.Titular;
    }

    /// <summary>
    /// Mapea el código del catálogo de tipo de contacto a texto legible (usado en otros flujos; en ficha-cliente/info no se usa, siempre se envía "titular").
    /// </summary>
    public static string MapearTipoContacto(string idCatTipoContacto)
    {
        if (string.IsNullOrWhiteSpace(idCatTipoContacto))
        {
            return TipoContacto.Titular;
        }

        var tipoUpper = idCatTipoContacto.ToUpperInvariant();
        if (tipoUpper.Contains("TITULAR"))
        {
            return TipoContacto.Titular;
        }

        if (tipoUpper.Contains("CONYUGE") || tipoUpper.Contains("CÓNYUGE") || tipoUpper.Contains("CONYUGUE"))
        {
            return TipoContacto.Conyuge;
        }

        return TipoContacto.Otro;
    }

    /// <summary>
    /// Determina el tipo de teléfono basándose en el número (códigos de área Ecuador).
    /// Celular: 10 dígitos que empiezan con 0 (ej. 0959555995) o 9 dígitos que empiezan con 9; retorna "09".
    /// </summary>
    public static string DeterminarTipoTelefono(string telefono)
    {
        if (string.IsNullOrWhiteSpace(telefono))
        {
            return TipoTelefono.Celular;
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

        // Celular: 10 dígitos empezando con 0 (09XXXXXXXX) o 9 dígitos empezando con 9 (9XXXXXXXX)
        var esCelular = (numeroLimpio.Length == 10 && numeroLimpio.StartsWith("09"))
            || (numeroLimpio.Length == 9 && numeroLimpio.StartsWith('9'));
        if (esCelular)
        {
            return TipoTelefono.Celular;
        }

        if (numeroLimpio.StartsWith("02"))
        {
            return TipoTelefono.Pichincha;
        }

        if (numeroLimpio.StartsWith("03"))
        {
            return TipoTelefono.Azuay;
        }

        if (numeroLimpio.StartsWith("04"))
        {
            return TipoTelefono.Guayas;
        }

        return TipoTelefono.Otros;
    }

    /// <summary>
    /// Formatea el teléfono para mostrar según el tipo.
    /// Celular (09): 2 espacios cada 3 números, ej. "098 675 2950".
    /// Fijo (02/03/04): guión después del código de área y separación a los 3 caracteres, ej. "02-277 9231".
    /// </summary>
    /// <param name="telefono">Número de teléfono sin formato o con formato.</param>
    /// <param name="tipoTelefono">Tipo devuelto por <see cref="DeterminarTipoTelefono"/> ("09", "02-pichincha", etc.).</param>
    public static string FormatearTelefono(string telefono, string tipoTelefono)
    {
        if (string.IsNullOrWhiteSpace(telefono))
        {
            return string.Empty;
        }

        var numeroLimpio = NormalizarNumeroParaFormato(telefono);
        if (string.IsNullOrWhiteSpace(numeroLimpio))
        {
            return telefono.Trim();
        }

        if (tipoTelefono == TipoTelefono.Celular)
        {
            return numeroLimpio.Length == 10 || numeroLimpio.Length == 9
                ? FormatearCelular(numeroLimpio)
                : telefono.Trim();
        }

        var formateadoFijo = FormatearFijoSiAplica(numeroLimpio, tipoTelefono);
        if (formateadoFijo != null)
        {
            return formateadoFijo;
        }

        return telefono.Trim();
    }

    /// <summary>
    /// Normaliza el número quitando espacios, guiones, paréntesis, + y prefijo 593.
    /// </summary>
    private static string NormalizarNumeroParaFormato(string telefono)
    {
        var numeroLimpio = telefono.Replace(" ", string.Empty)
            .Replace("-", string.Empty)
            .Replace("(", string.Empty)
            .Replace(")", string.Empty)
            .Replace("+", string.Empty)
            .Trim();
        if (numeroLimpio.StartsWith("593"))
        {
            numeroLimpio = numeroLimpio.Substring(3);
        }

        return numeroLimpio;
    }

    /// <summary>
    /// Formatea número celular (10 o 9 dígitos) con espacios cada 3 caracteres.
    /// </summary>
    private static string FormatearCelular(string numeroLimpio)
    {
        return $"{numeroLimpio.Substring(0, 3)} {numeroLimpio.Substring(3, 3)} {numeroLimpio.Substring(6)}";
    }

    /// <summary>
    /// Formatea número fijo (02/03/04) si tipo y número coinciden; si no, retorna null.
    /// </summary>
    private static string? FormatearFijoSiAplica(string numeroLimpio, string tipoTelefono)
    {
        if (numeroLimpio.Length < 9)
        {
            return null;
        }

        if (tipoTelefono.StartsWith(TipoTelefono.Prefijo02, StringComparison.Ordinal) && numeroLimpio.StartsWith("02"))
        {
            return FormatearFijoConPrefijo(numeroLimpio, "02");
        }

        if (tipoTelefono.StartsWith(TipoTelefono.Prefijo03, StringComparison.Ordinal) && numeroLimpio.StartsWith("03"))
        {
            return FormatearFijoConPrefijo(numeroLimpio, "03");
        }

        if (tipoTelefono.StartsWith(TipoTelefono.Prefijo04, StringComparison.Ordinal) && numeroLimpio.StartsWith("04"))
        {
            return FormatearFijoConPrefijo(numeroLimpio, "04");
        }

        return null;
    }

    private static string FormatearFijoConPrefijo(string numeroLimpio, string prefijo)
    {
        var resto = numeroLimpio.Substring(2);
        return resto.Length >= 7
            ? $"{prefijo}-{resto.Substring(0, 3)} {resto.Substring(3)}"
            : $"{prefijo}-{resto}";
    }
}
