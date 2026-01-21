using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar datos de clientes agrupados por sponsor
/// </summary>
public class ConsultarDatosClientePorSponsorCasoDeUso
{
    private readonly IServicioDatosClientePorSponsor _servicio;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarDatosClientePorSponsorCasoDeUso(
        IServicioDatosClientePorSponsor servicio,
        ILoggerPort loggerEventGrid)
    {
        _servicio = servicio ?? throw new ArgumentNullException(nameof(servicio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de datos de clientes por sponsor
    /// </summary>
    public async Task<ConsultarDatosClientePorSponsorResponse> EjecutarAsync(
        ConsultarDatosClientePorSponsorRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener datos desde el servicio del dominio
            var datosDominio = await _servicio.ObtenerDatosAsync(
                request.NumeroIdentificacion,
                request.IdSponsor,
                cancellationToken);

            // Transformar cada dato del dominio a un DTO (cada cliente tiene su propio sponsor)
            var clientesPorSponsor = datosDominio
                .Select(d => new ClientePorSponsorDto
                {
                    Id = d.IdSponsor.ToString(),
                    Nombre = d.NombreSponsor,
                    Identificacion = d.NumeroIdentificacion,
                    Ubicacion = d.Ubicacion,
                    Email = d.Email,
                    Contactos = d.Contactos
                        .Select(c => MapearContactoADto(c))
                        .ToList()
                })
                .ToList();

            return new ConsultarDatosClientePorSponsorResponse
            {
                ClientesPorSponsor = clientesPorSponsor
            };
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar datos de cliente por sponsor",
                ex,
                new Dictionary<string, string>
                {
                    { "NumeroIdentificacion", request.NumeroIdentificacion ?? "null" },
                    { "IdSponsor", request.IdSponsor?.ToString() ?? "null" },
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Mapea un contacto del dominio a un DTO de aplicación
    /// </summary>
    private static ContactoClienteDto MapearContactoADto(ContactoClienteDominio contacto)
    {
        // Mapear tipo de contacto desde catálogo a texto legible
        var tipo = MapearTipoContacto(contacto.TipoContacto);

        // Determinar tipo de teléfono y número
        var (tipoTelefono, numero) = DeterminarTipoTelefonoYNumero(contacto);

        return new ContactoClienteDto
        {
            Tipo = tipo,
            TipoTelefono = tipoTelefono,
            Numero = numero
        };
    }

    /// <summary>
    /// Mapea el código del catálogo de tipo de contacto a texto legible
    /// </summary>
    private static string MapearTipoContacto(string idCatTipoContacto)
    {
        if (string.IsNullOrWhiteSpace(idCatTipoContacto))
        {
            return "Otro";
        }

        var tipoUpper = idCatTipoContacto.ToUpperInvariant();

        // Mapear códigos comunes de catálogo
        if (tipoUpper.Contains("TITULAR") || tipoUpper.Contains("TITULAR"))
        {
            return "Titular";
        }

        if (tipoUpper.Contains("CONYUGE") || tipoUpper.Contains("CÓNYUGE") || tipoUpper.Contains("CONYUGUE"))
        {
            return "Cónyuge";
        }

        if (tipoUpper.Contains("DEPENDIENTE") || tipoUpper.Contains("HIJO"))
        {
            return "Dependiente";
        }

        // Por defecto
        return "Otro";
    }

    /// <summary>
    /// Determina el tipo de teléfono y el número a usar
    /// Prioriza celular sobre fijo
    /// </summary>
    private static (string TipoTelefono, string Numero) DeterminarTipoTelefonoYNumero(ContactoClienteDominio contacto)
    {
        // Buscar primero un celular (normalmente Telefono2 o Telefono3)
        if (!string.IsNullOrWhiteSpace(contacto.Telefono2))
        {
            var telefono2 = contacto.Telefono2.Trim();
            if (EsCelular(telefono2))
            {
                return ("Celular", telefono2);
            }
        }

        if (!string.IsNullOrWhiteSpace(contacto.Telefono3))
        {
            var telefono3 = contacto.Telefono3.Trim();
            if (EsCelular(telefono3))
            {
                return ("Celular", telefono3);
            }
        }

        // Si hay Telefono principal, usarlo
        if (!string.IsNullOrWhiteSpace(contacto.Telefono))
        {
            var telefono = contacto.Telefono.Trim();
            if (EsCelular(telefono))
            {
                return ("Celular", telefono);
            }
            return ("Fijo", telefono);
        }

        // Usar Telefono2 o Telefono3 como fijo si no hay celular
        if (!string.IsNullOrWhiteSpace(contacto.Telefono2))
        {
            return ("Fijo", contacto.Telefono2.Trim());
        }

        if (!string.IsNullOrWhiteSpace(contacto.Telefono3))
        {
            return ("Fijo", contacto.Telefono3.Trim());
        }

        return ("Fijo", string.Empty);
    }

    /// <summary>
    /// Determina si un número de teléfono es celular
    /// En Ecuador, los celulares generalmente tienen 9 dígitos y empiezan con 09
    /// </summary>
    private static bool EsCelular(string telefono)
    {
        if (string.IsNullOrWhiteSpace(telefono))
        {
            return false;
        }

        // Remover espacios, guiones y paréntesis
        var numeroLimpio = telefono.Replace(" ", "")
            .Replace("-", "")
            .Replace("(", "")
            .Replace(")", "")
            .Replace("+", "");

        // Si tiene código de país (593), removerlo
        if (numeroLimpio.StartsWith("593"))
        {
            numeroLimpio = numeroLimpio.Substring(3);
        }

        // En Ecuador, los celulares tienen 9 dígitos y empiezan con 09
        if (numeroLimpio.Length == 9 && numeroLimpio.StartsWith("09"))
        {
            return true;
        }

        // También puede empezar con 9 directamente (sin el 0)
        if (numeroLimpio.Length == 9 && numeroLimpio.StartsWith("9"))
        {
            return true;
        }

        return false;
    }
}
