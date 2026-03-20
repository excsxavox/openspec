using System.Linq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Entidades;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;
using Venta = SaludSa.Ventas.Core.Certificado.Entidades.Venta;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar datos de clientes agrupados por sponsor
/// </summary>
public class ConsultarDatosClientePorSponsorCasoDeUso : IConsultarDatosClientePorSponsorCasoDeUso
{
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IContactoRepositorio _contactoRepositorio;
    private readonly IServicioCompania _servicioCompania;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="ConsultarDatosClientePorSponsorCasoDeUso"/>.
    /// </summary>
    public ConsultarDatosClientePorSponsorCasoDeUso(
        IVentaRepositorio ventaRepositorio,
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        IContactoRepositorio contactoRepositorio,
        IServicioCompania servicioCompania,
        IServicioCatalogos servicioCatalogos,
        ILoggerPort logger)
    {
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _contactoRepositorio = contactoRepositorio ?? throw new ArgumentNullException(nameof(contactoRepositorio));
        _servicioCompania = servicioCompania ?? throw new ArgumentNullException(nameof(servicioCompania));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la consulta de datos de clientes por sponsor
    /// </summary>
    public async Task<ConsultarDatosClientePorSponsorResponse> EjecutarAsync(
        ConsultarDatosClientePorSponsorRequest request,
        CancellationToken cancellationToken = default)
    {
        // Obtener datos desde los repositorios
        var datosDominio = await ObtenerDatosAsync(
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

    /// <summary>
    /// Obtiene datos de clientes agrupados por sponsor
    /// </summary>
    private async Task<IEnumerable<DatosClientePorSponsor>> ObtenerDatosAsync(
        string? numeroIdentificacion,
        Guid? idSponsor,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(numeroIdentificacion))
        {
            return await ObtenerDatosPorNumeroIdentificacionAsync(
                numeroIdentificacion, idSponsor, cancellationToken);
        }

        return await ObtenerDatosTodosIntervinientesAsync(idSponsor, cancellationToken);
    }

    /// <summary>
    /// Obtiene datos de cliente por número de identificación.
    /// Si solo se proporciona numeroIdentificacion (sin idSponsor), devuelve todos los sponsors activos a los que pertenece el cliente.
    /// Si además se proporciona idSponsor, filtra a ese sponsor.
    /// </summary>
    private async Task<IEnumerable<DatosClientePorSponsor>> ObtenerDatosPorNumeroIdentificacionAsync(
        string numeroIdentificacion,
        Guid? idSponsor,
        CancellationToken cancellationToken)
    {
        var filtros = new ConsultarIntervinientesFiltros(
            NumeroIdentificacion: numeroIdentificacion.Trim(),
            IdCompania: idSponsor);
        var intervinientes = await _intervinienteRepositorio.ConsultarTodosAsync(filtros, cancellationToken)
            ?? new List<Interviniente>();
        var intervinientesActivos = intervinientes.Where(i => i.Activo).ToList();

        if (intervinientesActivos.Count == 0)
        {
            return Enumerable.Empty<DatosClientePorSponsor>();
        }

        var resultados = new List<DatosClientePorSponsor>();
        foreach (var interviniente in intervinientesActivos)
        {
            var datos = await ConstruirDatosClientePorSponsorAsync(interviniente, cancellationToken);
            if (datos != null)
            {
                resultados.Add(datos);
            }
        }

        return resultados;
    }

    /// <summary>
    /// Obtiene datos de todos los intervinientes que cumplan con los filtros
    /// </summary>
    private async Task<IEnumerable<DatosClientePorSponsor>> ObtenerDatosTodosIntervinientesAsync(
        Guid? idSponsor,
        CancellationToken cancellationToken)
    {
        var filtros = new ConsultarIntervinientesFiltros(IdCompania: idSponsor);
        var intervinientes = await _intervinienteRepositorio.ConsultarTodosAsync(filtros, cancellationToken)
            ?? new List<Interviniente>();

        // Filtrar solo los activos
        var intervinientesActivos = intervinientes.Where(i => i.Activo).ToList();
        var resultados = new List<DatosClientePorSponsor>();

        foreach (var interviniente in intervinientesActivos)
        {
            var datos = await ConstruirDatosClientePorSponsorAsync(interviniente, cancellationToken);

            if (datos != null)
            {
                resultados.Add(datos);
            }
        }

        return resultados;
    }

    /// <summary>
    /// Construye los datos de cliente por sponsor desde un interviniente
    /// </summary>
    private async Task<DatosClientePorSponsor?> ConstruirDatosClientePorSponsorAsync(
        Interviniente interviniente,
        CancellationToken cancellationToken)
    {
        // Obtener cliente asociado al interviniente
        var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
            interviniente.IdIntervinientes, cancellationToken);
        if (cliente == null || !cliente.Activo)
        {
            return null;
        }
        
        // Obtener contactos del cliente
        var contactos = await _contactoRepositorio.ConsultarTodosAsync(
            cliente.IdClientes,
            new ConsultarContactosFiltros(),
            cancellationToken) ?? new List<Contacto>();

        var contactosActivos = contactos.Where(c => c.Activo).ToList();
        
        // Construir ubicación desde provincia y ciudad (nombres desde catálogo)
        var ubicacion = await ConstruirUbicacionAsync(interviniente.IdCatProvincia, interviniente.IdCatCiudad, cancellationToken);
        
        // Obtener nombre del sponsor desde la base de datos
        var nombreSponsor = await ObtenerNombreSponsorAsync(interviniente.IdCompania, cancellationToken);
        
        // Construir lista de contactos del dominio
        // Cada contacto puede tener múltiples teléfonos, pero los agrupamos por tipo de contacto
        var contactosDominio = contactosActivos.SelectMany(c => ExpandirContactosPorTelefono(c)).ToList();

        var emailDesdeTablaContactos = ResolverEmailDesdeContactosPorCliente(contactosActivos);
        var email = !string.IsNullOrWhiteSpace(emailDesdeTablaContactos)
            ? emailDesdeTablaContactos
            : interviniente.CorreoElectronico ?? string.Empty;

        return new DatosClientePorSponsor
        {
            IdSponsor = interviniente.IdCompania,
            NombreSponsor = nombreSponsor,
            NumeroIdentificacion = interviniente.NumeroIdentificacion ?? string.Empty,
            Ubicacion = ubicacion,
            Email = email,
            Contactos = contactosDominio
        };
    }

    /// <summary>
    /// Obtiene el correo desde la tabla <c>Clientes.Contactos</c> asociada al cliente.
    /// Prioriza un contacto activo de tipo titular con correo; si no hay, el primer contacto con correo.
    /// </summary>
    private static string ResolverEmailDesdeContactosPorCliente(IReadOnlyList<Contacto> contactos)
    {
        if (contactos.Count == 0)
        {
            return string.Empty;
        }

        static bool TieneCorreo(Contacto c) => !string.IsNullOrWhiteSpace(c.Correo);

        static bool EsTipoTitular(Contacto c) =>
            !string.IsNullOrWhiteSpace(c.IdCatTipoContacto) &&
            c.IdCatTipoContacto.Contains("TITULAR", StringComparison.OrdinalIgnoreCase);

        var titularConCorreo = contactos.FirstOrDefault(c => TieneCorreo(c) && EsTipoTitular(c));
        if (titularConCorreo != null)
        {
            return titularConCorreo.Correo.Trim();
        }

        var conCorreo = contactos.FirstOrDefault(TieneCorreo);
        return conCorreo != null ? conCorreo.Correo.Trim() : string.Empty;
    }

    /// <summary>
    /// Construye la ubicación desde provincia y ciudad resolviendo los nombres en el catálogo.
    /// </summary>
    private async Task<string> ConstruirUbicacionAsync(
        string? idCatProvincia,
        string? idCatCiudad,
        CancellationToken cancellationToken)
    {
        var nombreCiudad = await ObtenerNombreCiudadAsync(idCatCiudad, cancellationToken);
        var nombreProvincia = await ObtenerNombreProvinciaAsync(idCatProvincia, cancellationToken);
        var ciudad = !string.IsNullOrWhiteSpace(nombreCiudad) ? nombreCiudad : "N/A";
        var provincia = !string.IsNullOrWhiteSpace(nombreProvincia) ? nombreProvincia : "N/A";
        return $"{ciudad}, {provincia} - Ecuador";
    }

    /// <summary>
    /// Obtiene el nombre de la ciudad desde el catálogo usando código o GUID.
    /// </summary>
    private async Task<string?> ObtenerNombreCiudadAsync(string? codigoCiudad, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoCiudad))
            return null;
        try
        {
            var catalogo = await _servicioCatalogos.ObtenerCatalogoCompletoAsync("ciudades", cancellationToken);
            if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
                return null;
            if (Guid.TryParse(codigoCiudad, out var guidCiudad))
            {
                var variablePorGuid = catalogo.Variables
                    .FirstOrDefault(v => v.EstaActiva && v.IdCatalogoDetalles == guidCiudad);
                if (variablePorGuid != null)
                    return variablePorGuid.Descripcion;
            }
            var codigoNormalizado = codigoCiudad.Trim().ToUpperInvariant();
            var variable = catalogo.Variables
                .FirstOrDefault(v => v.EstaActiva &&
                    (string.Equals(v.CodigoVariable, codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(v.CodigoVariable?.Replace("@", "").Replace("prm", "").Replace("_", ""), codigoNormalizado, StringComparison.OrdinalIgnoreCase)));
            return variable?.Descripcion;
        }
        catch (Exception ex)
        {
            _logger.Error($"Error al obtener nombre de ciudad desde catálogo (código: {codigoCiudad})", ex);
            return null;
        }
    }

    /// <summary>
    /// Obtiene el nombre de la provincia desde el catálogo usando código o GUID.
    /// </summary>
    private async Task<string?> ObtenerNombreProvinciaAsync(string? codigoProvincia, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoProvincia))
            return null;
        try
        {
            var catalogo = await _servicioCatalogos.ObtenerCatalogoCompletoAsync("provincias", cancellationToken);
            if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
                return null;
            if (Guid.TryParse(codigoProvincia, out var guidProvincia))
            {
                var variablePorGuid = catalogo.Variables
                    .FirstOrDefault(v => v.EstaActiva && v.IdCatalogoDetalles == guidProvincia);
                if (variablePorGuid != null)
                    return variablePorGuid.Descripcion;
            }
            var codigoNormalizado = codigoProvincia.Trim().ToUpperInvariant();
            var variable = catalogo.Variables
                .FirstOrDefault(v => v.EstaActiva &&
                    (string.Equals(v.CodigoVariable, codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(v.CodigoVariable?.Replace("@", "").Replace("prm", "").Replace("_", ""), codigoNormalizado, StringComparison.OrdinalIgnoreCase)));
            return variable?.Descripcion;
        }
        catch (Exception ex)
        {
            _logger.Error($"Error al obtener nombre de provincia desde catálogo (código: {codigoProvincia})", ex);
            return null;
        }
    }

    /// <summary>
    /// Obtiene el nombre del sponsor (mismo catálogo que Ventas: gRPC Usuarios → CompaniaNegocio por IdTenant + Companias.RazonSocial).
    /// </summary>
    private async Task<string> ObtenerNombreSponsorAsync(Guid idTenant, CancellationToken cancellationToken)
    {
        try
        {
            var resultadoNombreCompania = await _servicioCompania.ObtenerNombreCompaniaAsync(idTenant, cancellationToken);
            
            // Si el resultado es exitoso y tiene valor, usarlo
            if (resultadoNombreCompania.EsExitoso && !string.IsNullOrWhiteSpace(resultadoNombreCompania.Valor))
            {
                return resultadoNombreCompania.Valor;
            }
            
            // Si no se encuentra, usar un nombre genérico como fallback
            return $"Sponsor {idTenant.ToString().Substring(0, 8)}";
        }
        catch (Exception)
        {
            // Retornar nombre genérico como fallback en caso de error
            return $"Sponsor {idTenant.ToString().Substring(0, 8)}";
        }
    }

    /// <summary>
    /// Expande un contacto en múltiples contactos si tiene varios teléfonos
    /// </summary>
    private static List<ContactoClienteDominio> ExpandirContactosPorTelefono(Contacto contacto)
    {
        var contactos = new List<ContactoClienteDominio>();
        
        // Parsear el JSON de teléfonos
        var (telefono1, telefono2, telefono3) = TelefonosJsonHelper.ParsearTelefonos(contacto.Telefonos);
        
        // Crear un contacto por cada teléfono disponible
        if (!string.IsNullOrWhiteSpace(telefono1))
        {
            contactos.Add(new ContactoClienteDominio
            {
                TipoContacto = contacto.IdCatTipoContacto,
                Telefono = telefono1,
                Telefono2 = telefono2,
                Telefono3 = telefono3
            });
        }
        else if (!string.IsNullOrWhiteSpace(telefono2))
        {
            // Si no hay telefono1 pero hay telefono2, usar telefono2 como principal
            contactos.Add(new ContactoClienteDominio
            {
                TipoContacto = contacto.IdCatTipoContacto,
                Telefono = telefono2,
                Telefono2 = telefono3,
                Telefono3 = null
            });
        }
        else if (!string.IsNullOrWhiteSpace(telefono3))
        {
            // Si solo hay telefono3, usarlo como principal
            contactos.Add(new ContactoClienteDominio
            {
                TipoContacto = contacto.IdCatTipoContacto,
                Telefono = telefono3,
                Telefono2 = null,
                Telefono3 = null
            });
        }

        return contactos;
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
        var ventas = await _ventaRepositorio.ConsultarTodosAsync(filtrosVentas, cancellationToken)
            ?? new List<Venta>();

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
        catch (Exception ex)
        {
            _logger.Error("Error al obtener cliente por número de identificación", ex);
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
