using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Venta = SaludSa.Ventas.Core.Certificado.Entidades.Venta;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar datos de clientes agrupados por sponsor
/// </summary>
public class ConsultarDatosClientePorSponsorCasoDeUso
{
    private readonly IServicioDatosClientePorSponsor _servicio;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarDatosClientePorSponsorCasoDeUso(
        IServicioDatosClientePorSponsor servicio,
        IVentaRepositorio ventaRepositorio,
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _servicio = servicio ?? throw new ArgumentNullException(nameof(servicio));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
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
            
            // Obtener sponsors únicos con estadísticas ligados al cliente
            var sponsorsUnicos = await ObtenerSponsorsConEstadisticasAsync(
                datosDominio,
                request.NumeroIdentificacion,
                cancellationToken);
            
            return new ConsultarDatosClientePorSponsorResponse
            {
                ClientesPorSponsor = clientesPorSponsor,
                Sponsors = sponsorsUnicos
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
        if (tipoUpper.Contains("TITULAR"))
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
    /// Obtiene sponsors únicos con estadísticas (titulares, contratantes, total)
    /// </summary>
    private async Task<List<SponsorSimpleDto>> ObtenerSponsorsConEstadisticasAsync(
        IEnumerable<DatosClientePorSponsor> datosDominio,
        string? numeroIdentificacion,
        CancellationToken cancellationToken)
    {
        // Obtener sponsors únicos básicos
        var sponsorsUnicos = datosDominio
            .GroupBy(d => d.IdSponsor)
            .Select(g => new
            {
                IdSponsor = g.Key,
                NombreSponsor = g.First().NombreSponsor
            })
            .ToList();

        // Si no hay número de identificación, retornar sponsors sin estadísticas
        if (string.IsNullOrWhiteSpace(numeroIdentificacion))
        {
            return sponsorsUnicos
                .Select(s => new SponsorSimpleDto
                {
                    Id = s.IdSponsor.ToString(),
                    Nombre = s.NombreSponsor,
                    Titular = 0,
                    Contratante = 0,
                    Total = 0
                })
                .ToList();
        }

        // Obtener cliente desde número de identificación para calcular estadísticas
        var cliente = await ObtenerClientePorNumeroIdentificacionAsync(numeroIdentificacion, cancellationToken);
        if (cliente == null)
        {
            // Si no se encuentra el cliente, retornar sponsors sin estadísticas
            return sponsorsUnicos
                .Select(s => new SponsorSimpleDto
                {
                    Id = s.IdSponsor.ToString(),
                    Nombre = s.NombreSponsor,
                    Titular = 0,
                    Contratante = 0,
                    Total = 0
                })
                .ToList();
        }

        // Obtener ventas del cliente
        var filtrosVentas = new ConsultarVentasFiltros(IdsClientes: new[] { cliente.IdClientes });
        var ventas = await _ventaRepositorio.ConsultarTodosAsync(filtrosVentas, cancellationToken);

        // Calcular estadísticas por sponsor
        var estadisticasPorSponsor = ventas
            .GroupBy(v => v.IdCompania)
            .ToDictionary(
                g => g.Key,
                g => new
                {
                    Titulares = g.Count(v => v.IdClienteTipoTitular == cliente.IdClientes),
                    Contratantes = g.Count(v => v.IdClienteTipoContratante == cliente.IdClientes)
                });

        // Construir lista de sponsors con estadísticas
        return sponsorsUnicos
            .Select(s =>
            {
                var estadisticas = estadisticasPorSponsor.GetValueOrDefault(s.IdSponsor);
                var titular = estadisticas?.Titulares ?? 0;
                var contratante = estadisticas?.Contratantes ?? 0;
                return new SponsorSimpleDto
                {
                    Id = s.IdSponsor.ToString(),
                    Nombre = s.NombreSponsor,
                    Titular = titular,
                    Contratante = contratante,
                    Total = titular + contratante
                };
            })
            .ToList();
    }

    /// <summary>
    /// Obtiene el cliente por número de identificación
    /// </summary>
    private async Task<Cliente.Dominio.Entidades.Cliente?> ObtenerClientePorNumeroIdentificacionAsync(
        string numeroIdentificacion,
        CancellationToken cancellationToken)
    {
        try
        {
            // Buscar interviniente por número de identificación
            var interviniente = await _intervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
                numeroIdentificacion.Trim(),
                cancellationToken);

            if (interviniente == null || !interviniente.Activo)
            {
                return null;
            }

            // Obtener cliente asociado al interviniente
            return await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
                interviniente.IdIntervinientes,
                cancellationToken);
        }
        catch
        {
            return null;
        }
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
        if (numeroLimpio.Length == 9 && numeroLimpio.StartsWith('9'))
        {
            return true;
        }
        return false;
    }
}
