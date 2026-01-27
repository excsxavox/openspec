using System.Globalization;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.CasosDeUso;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar información completa del cliente
/// </summary>
public class ConsultarInfoClienteCasoDeUso
{
    private readonly IServicioInfoCliente _servicio;
    private readonly IServicioDatosClientePorSponsor _servicioDatosClientePorSponsor;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarInfoClienteCasoDeUso(
        IServicioInfoCliente servicio,
        IServicioDatosClientePorSponsor servicioDatosClientePorSponsor,
        IServicioCatalogos servicioCatalogos,
        ILoggerPort loggerEventGrid)
    {
        _servicio = servicio ?? throw new ArgumentNullException(nameof(servicio));
        _servicioDatosClientePorSponsor = servicioDatosClientePorSponsor ?? throw new ArgumentNullException(nameof(servicioDatosClientePorSponsor));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de información completa del cliente
    /// </summary>
    public async Task<ConsultarInfoClienteResponse> EjecutarAsync(
        ConsultarInfoClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener información del cliente desde el servicio del dominio
            var infoCliente = await _servicio.ObtenerInfoAsync(
                request.NumeroIdentificacion,
                request.IdCliente,
                cancellationToken);

            if (infoCliente == null)
            {
                // Retornar respuesta vacía si no se encuentra el cliente
                return new ConsultarInfoClienteResponse
                {
                    OpcionesSelects = request.IncluirOpcionesSelects 
                        ? await ObtenerOpcionesSelectsAsync(cancellationToken) 
                        : null
                };
            }

            // Obtener datos por sponsor
            var datosPorSponsor = await ObtenerDatosPorSponsorAsync(
                infoCliente.NumeroIdentificacion,
                cancellationToken);

            // Construir respuesta
            var respuesta = new ConsultarInfoClienteResponse
            {
                DatosGenerales = MapearDatosGenerales(infoCliente),
                DatosContacto = MapearDatosContacto(infoCliente),
                // ClienteDirecciones: Se envía vacío (no se consulta de BD)
                DireccionDomicilio = new DireccionDto(), // Objeto vacío
                DireccionLaboral = new DireccionDto(), // Objeto vacío
                DatosPorSponsor = datosPorSponsor,
                OpcionesSelects = request.IncluirOpcionesSelects 
                    ? await ObtenerOpcionesSelectsAsync(cancellationToken) 
                    : null
            };

            return respuesta;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar información del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { "NumeroIdentificacion", request.NumeroIdentificacion ?? "null" },
                    { "IdCliente", request.IdCliente?.ToString() ?? "null" },
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Mapea datos generales del dominio a DTO
    /// </summary>
    private static DatosGeneralesDto MapearDatosGenerales(InfoClienteDominio info)
    {
        return new DatosGeneralesDto
        {
            Nombres = info.Nombres ?? string.Empty,
            Apellidos = info.Apellidos ?? string.Empty,
            Provincia = info.IdCatProvinciaResidencia, // Por ahora usar ID, se puede mejorar consultando catálogo
            Ciudad = info.IdCatCiudadResidencia, // Por ahora usar ID, se puede mejorar consultando catálogo
            Parroquia = null, // No está en el modelo actual
            Genero = info.IdCatGenero, // Por ahora usar ID, se puede mejorar consultando catálogo
            FechaNacimiento = info.FechaNacimiento?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? string.Empty,
            EstadoCivil = info.IdCatEstadoCivil, // Por ahora usar ID, se puede mejorar consultando catálogo
            Identificacion = info.NumeroIdentificacion,
            FechaFallecimiento = string.Empty, // No está en el modelo actual
            PaisOrigen = info.IdCatNacionalidad, // Por ahora usar ID, se puede mejorar consultando catálogo
            NumeroHijos = "0" // No está en el modelo actual
        };
    }

    /// <summary>
    /// Mapea datos de contacto del dominio a DTO
    /// </summary>
    private static DatosContactoDto MapearDatosContacto(InfoClienteDominio info)
    {
        var contactos = new List<ContactoInfoDto>();

        foreach (var contacto in info.Contactos)
        {
            // Expandir cada contacto en múltiples entradas si tiene varios teléfonos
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
    /// Mapea una dirección del dominio a DTO
    /// </summary>
    private static DireccionDto MapearDireccion(DireccionDominio? direccion)
    {
        if (direccion == null)
        {
            return new DireccionDto();
        }

        return new DireccionDto
        {
            CallePrincipal = direccion.CallePrincipal,
            CalleSecundaria = direccion.CalleSecundaria ?? string.Empty,
            NumeroCasa = direccion.NumeroCasa,
            Sector = direccion.Sector,
            Referencia = direccion.Referencia ?? string.Empty
        };
    }

    /// <summary>
    /// Obtiene datos por sponsor usando el servicio existente
    /// </summary>
    private async Task<List<ClientePorSponsorDto>> ObtenerDatosPorSponsorAsync(
        string numeroIdentificacion,
        CancellationToken cancellationToken)
    {
        try
        {
            var datosDominio = await _servicioDatosClientePorSponsor.ObtenerDatosAsync(
                numeroIdentificacion,
                null,
                cancellationToken);

            return datosDominio
                .Select(d => new ClientePorSponsorDto
                {
                    Id = d.IdSponsor.ToString(),
                    Nombre = d.NombreSponsor,
                    Identificacion = d.NumeroIdentificacion,
                    Ubicacion = d.Ubicacion,
                    Email = d.Email,
                    Contactos = d.Contactos
                        .Select(c => new ContactoClienteDto
                        {
                            Tipo = MapearTipoContacto(c.TipoContacto),
                            TipoTelefono = DeterminarTipoTelefono(c.Telefono),
                            Numero = FormatearTelefono(c.Telefono)
                        })
                        .ToList()
                })
                .ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al obtener datos por sponsor",
                new Dictionary<string, string>
                {
                    { "NumeroIdentificacion", numeroIdentificacion },
                    { "Mensaje", ex.Message }
                });
            return new List<ClientePorSponsorDto>();
        }
    }

    /// <summary>
    /// Obtiene opciones de selects desde catálogos
    /// </summary>
    private async Task<OpcionesSelectsDto> ObtenerOpcionesSelectsAsync(CancellationToken cancellationToken)
    {
        try
        {
            // Obtener catálogos desde el servicio
            var provincias = await ObtenerCatalogoAsync("provincias", cancellationToken);
            var generos = await ObtenerCatalogoAsync("generos", cancellationToken);
            var estadosCiviles = await ObtenerCatalogoAsync("estadosCiviles", cancellationToken);
            var paises = await ObtenerCatalogoAsync("nacionalidades", cancellationToken);
            var tiposContacto = await ObtenerCatalogoAsync("tiposContacto", cancellationToken);

            return new OpcionesSelectsDto
            {
                Provincias = MapearCatalogoAOpciones(provincias),
                Ciudades = new List<OpcionSelectDto>(), // Se carga dinámicamente según provincia seleccionada
                Parroquias = new List<OpcionSelectDto>(), // No disponible en catálogos actuales
                Generos = MapearCatalogoAOpciones(generos),
                EstadosCiviles = MapearCatalogoAOpciones(estadosCiviles),
                Paises = MapearCatalogoAOpciones(paises),
                TiposContacto = MapearCatalogoAOpciones(tiposContacto),
                TiposTelefono = GenerarTiposTelefono() // Generar desde lógica de negocio
            };
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al obtener opciones de selects",
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            // Retornar opciones vacías en caso de error
            return new OpcionesSelectsDto();
        }
    }

    /// <summary>
    /// Obtiene un catálogo desde el servicio
    /// </summary>
    private async Task<CatalogoCompleto?> ObtenerCatalogoAsync(string codigo, CancellationToken cancellationToken)
    {
        try
        {
            return await _servicioCatalogos.ObtenerCatalogoCompletoAsync(codigo, cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Mapea un catálogo a opciones de select
    /// </summary>
    private static List<OpcionSelectDto> MapearCatalogoAOpciones(CatalogoCompleto? catalogo)
    {
        if (catalogo == null || catalogo.Variables == null)
        {
            return new List<OpcionSelectDto>();
        }

        return catalogo.Variables
            .Where(v => v.EstaActiva)
            .Select(v => new OpcionSelectDto
            {
                Value = v.CodigoVariable.ToLowerInvariant().Replace("@", "").Replace("prm", ""),
                Label = v.Descripcion
            })
            .ToList();
    }

    /// <summary>
    /// Genera tipos de teléfono basándose en códigos de área comunes de Ecuador
    /// </summary>
    private static List<OpcionSelectDto> GenerarTiposTelefono()
    {
        return new List<OpcionSelectDto>
        {
            new OpcionSelectDto { Value = "01-celular", Label = "01 - Celular" },
            new OpcionSelectDto { Value = "02-pichincha", Label = "02 - Pichincha" },
            new OpcionSelectDto { Value = "03-azuay", Label = "03 - Azuay" },
            new OpcionSelectDto { Value = "04-guayas", Label = "04 - Guayas" },
            new OpcionSelectDto { Value = "05-otros", Label = "05 - Otros" }
        };
    }

    /// <summary>
    /// Mapea el código del catálogo de tipo de contacto a texto legible
    /// </summary>
    private static string MapearTipoContacto(string idCatTipoContacto)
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
    /// Determina el tipo de teléfono basándose en el número
    /// </summary>
    private static string DeterminarTipoTelefono(string telefono)
    {
        if (string.IsNullOrWhiteSpace(telefono))
        {
            return "01-celular";
        }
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
        // Celular: 9 dígitos que empiezan con 09 o 9
        if (numeroLimpio.Length == 9 && (numeroLimpio.StartsWith("09") || numeroLimpio.StartsWith('9')))
        {
            return "01-celular";
        }
        // Fijo: determinar por código de área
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
    /// Formatea el teléfono para mostrar
    /// </summary>
    private static string FormatearTelefono(string telefono)
    {
        if (string.IsNullOrWhiteSpace(telefono))
        {
            return string.Empty;
        }
        // Mantener el formato original si ya tiene espacios o guiones
        if (telefono.Contains(' ') || telefono.Contains('-'))
        {
            return telefono.Trim();
        }
        // Formatear números sin formato
        var numeroLimpio = telefono.Replace("+", "").Replace("593", "").Trim();
        // Si es celular (9 dígitos), formatear como XXX XXX XXXX
        if (numeroLimpio.Length == 9)
        {
            return $"{numeroLimpio.Substring(0, 3)} {numeroLimpio.Substring(3, 3)} {numeroLimpio.Substring(6)}";
        }
        // Si es fijo, mantener formato original
        return telefono;
    }
}
