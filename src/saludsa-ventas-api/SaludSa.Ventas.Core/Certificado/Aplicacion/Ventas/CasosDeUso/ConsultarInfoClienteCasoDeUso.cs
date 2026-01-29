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
                DatosGenerales = await MapearDatosGeneralesAsync(infoCliente, cancellationToken),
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
    /// Mapea datos generales del dominio a DTO obteniendo nombres desde catálogos
    /// </summary>
    private async Task<DatosGeneralesDto> MapearDatosGeneralesAsync(
        InfoClienteDominio info,
        CancellationToken cancellationToken)
    {
        // Obtener nombres desde catálogos
        var nombreProvincia = await ObtenerNombreProvinciaAsync(info.IdCatProvinciaResidencia, cancellationToken);
        var nombreCiudad = await ObtenerNombreCiudadAsync(info.IdCatCiudadResidencia, cancellationToken);
        var nombreGenero = await ObtenerNombreGeneroAsync(info.IdCatGenero, cancellationToken);
        var nombreEstadoCivil = await ObtenerNombreEstadoCivilAsync(info.IdCatEstadoCivil, cancellationToken);
        var nombrePaisOrigen = await ObtenerNombrePaisOrigenAsync(info.IdCatNacionalidad, cancellationToken);

        return new DatosGeneralesDto
        {
            Nombres = info.Nombres ?? string.Empty,
            Apellidos = info.Apellidos ?? string.Empty,
            IdProvincia = info.IdCatProvinciaResidencia ?? string.Empty,
            Provincia = nombreProvincia ?? string.Empty,
            IdCiudad = info.IdCatCiudadResidencia ?? string.Empty,
            Ciudad = nombreCiudad ?? string.Empty,
            Parroquia = null, // No está en el modelo actual
            IdGenero = info.IdCatGenero ?? string.Empty,
            Genero = nombreGenero ?? string.Empty,
            FechaNacimiento = info.FechaNacimiento?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? string.Empty,
            IdEstadoCivil = info.IdCatEstadoCivil ?? string.Empty,
            EstadoCivil = nombreEstadoCivil ?? string.Empty,
            Identificacion = info.NumeroIdentificacion ?? string.Empty,
            FechaFallecimiento = string.Empty, // No está en el modelo actual
            IdPaisOrigen = info.IdCatNacionalidad ?? string.Empty,
            PaisOrigen = nombrePaisOrigen ?? string.Empty,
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

            var resultados = new List<ClientePorSponsorDto>();

            foreach (var d in datosDominio)
            {
                // Extraer ID de ciudad desde la ubicación (formato: "GUID_CIUDAD, GUID_PROVINCIA - Ecuador")
                var idCiudad = ExtraerIdCiudadDesdeUbicacion(d.Ubicacion);
                
                // Obtener nombre de la ciudad desde el catálogo
                var nombreCiudad = await ObtenerNombreCiudadAsync(idCiudad, cancellationToken);
                
                // Construir ubicación solo con el nombre de la ciudad (o cadena vacía si no se encuentra)
                var ubicacion = !string.IsNullOrWhiteSpace(nombreCiudad) ? nombreCiudad : string.Empty;

                resultados.Add(new ClientePorSponsorDto
                {
                    Id = d.IdSponsor.ToString(),
                    Nombre = d.NombreSponsor,
                    Identificacion = d.NumeroIdentificacion,
                    Ubicacion = ubicacion,
                    IdUbicacion = idCiudad ?? string.Empty,
                    Email = d.Email,
                    Contactos = d.Contactos
                        .Select(c => new ContactoClienteDto
                        {
                            Tipo = MapearTipoContacto(c.TipoContacto),
                            TipoTelefono = DeterminarTipoTelefono(c.Telefono),
                            Numero = FormatearTelefono(c.Telefono)
                        })
                        .ToList()
                });
            }

            return resultados;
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
    /// Extrae el ID de la ciudad desde el string de ubicación
    /// Formato esperado: "GUID_CIUDAD, GUID_PROVINCIA - Ecuador"
    /// </summary>
    private static string? ExtraerIdCiudadDesdeUbicacion(string ubicacion)
    {
        if (string.IsNullOrWhiteSpace(ubicacion))
        {
            return null;
        }

        // El formato es: "GUID_CIUDAD, GUID_PROVINCIA - Ecuador"
        // Extraer el primer GUID antes de la coma
        var partes = ubicacion.Split(',');
        if (partes.Length > 0)
        {
            var idCiudad = partes[0].Trim();
            // Validar que sea un GUID válido
            if (Guid.TryParse(idCiudad, out _))
            {
                return idCiudad;
            }
        }

        return null;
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
    /// Obtiene el nombre de la provincia desde el catálogo usando el código o GUID
    /// </summary>
    private async Task<string?> ObtenerNombreProvinciaAsync(
        string? codigoProvincia,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoProvincia))
        {
            return null;
        }

        try
        {
            var catalogo = await _servicioCatalogos.ObtenerCatalogoCompletoAsync("provincias", cancellationToken);
            if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
            {
                return null;
            }

            // Intentar parsear como GUID primero
            if (Guid.TryParse(codigoProvincia, out var guidProvincia))
            {
                var variablePorGuid = catalogo.Variables
                    .FirstOrDefault(v => v.EstaActiva && v.IdCatalogoDetalles == guidProvincia);
                
                if (variablePorGuid != null)
                {
                    return variablePorGuid.Descripcion;
                }
            }

            // Si no es GUID o no se encontró por GUID, buscar por código
            var codigoNormalizado = codigoProvincia.Trim().ToUpperInvariant();
            
            var variable = catalogo.Variables
                .FirstOrDefault(v => v.EstaActiva && 
                    (v.CodigoVariable.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                     v.CodigoVariable.Replace("@", "").Replace("prm", "").Replace("_", "").Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                     codigoNormalizado.Equals(v.CodigoVariable.Replace("@", "").Replace("prm", "").Replace("_", ""), StringComparison.OrdinalIgnoreCase)));

            return variable?.Descripcion;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al obtener nombre de provincia desde catálogo",
                new Dictionary<string, string>
                {
                    { "CodigoProvincia", codigoProvincia ?? "null" },
                    { "Mensaje", ex.Message }
                });
            return null;
        }
    }

    /// <summary>
    /// Obtiene el nombre de la ciudad desde el catálogo usando el código o GUID
    /// </summary>
    private async Task<string?> ObtenerNombreCiudadAsync(
        string? codigoCiudad,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoCiudad))
        {
            return null;
        }

        try
        {
            var catalogo = await _servicioCatalogos.ObtenerCatalogoCompletoAsync("ciudades", cancellationToken);
            if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
            {
                return null;
            }

            // Intentar parsear como GUID primero
            if (Guid.TryParse(codigoCiudad, out var guidCiudad))
            {
                var variablePorGuid = catalogo.Variables
                    .FirstOrDefault(v => v.EstaActiva && v.IdCatalogoDetalles == guidCiudad);
                
                if (variablePorGuid != null)
                {
                    return variablePorGuid.Descripcion;
                }
            }

            // Si no es GUID o no se encontró por GUID, buscar por código
            var codigoNormalizado = codigoCiudad.Trim().ToUpperInvariant();
            
            var variable = catalogo.Variables
                .FirstOrDefault(v => v.EstaActiva && 
                    (v.CodigoVariable.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                     v.CodigoVariable.Replace("@", "").Replace("prm", "").Replace("_", "").Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                     codigoNormalizado.Equals(v.CodigoVariable.Replace("@", "").Replace("prm", "").Replace("_", ""), StringComparison.OrdinalIgnoreCase)));

            return variable?.Descripcion;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al obtener nombre de ciudad desde catálogo",
                new Dictionary<string, string>
                {
                    { "CodigoCiudad", codigoCiudad ?? "null" },
                    { "Mensaje", ex.Message }
                });
            return null;
        }
    }

    /// <summary>
    /// Obtiene el nombre del género desde el catálogo usando el código o GUID
    /// </summary>
    private async Task<string?> ObtenerNombreGeneroAsync(
        string? codigoGenero,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoGenero))
        {
            return null;
        }

        try
        {
            var catalogo = await _servicioCatalogos.ObtenerCatalogoCompletoAsync("generos", cancellationToken);
            if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
            {
                return null;
            }

            // Intentar parsear como GUID primero
            if (Guid.TryParse(codigoGenero, out var guidGenero))
            {
                var variablePorGuid = catalogo.Variables
                    .FirstOrDefault(v => v.EstaActiva && v.IdCatalogoDetalles == guidGenero);
                
                if (variablePorGuid != null)
                {
                    return variablePorGuid.Descripcion;
                }
            }

            // Si no es GUID o no se encontró por GUID, buscar por código
            var codigoNormalizado = codigoGenero.Trim().ToUpperInvariant();
            
            var variable = catalogo.Variables
                .FirstOrDefault(v => v.EstaActiva && 
                    (v.CodigoVariable.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                     v.CodigoVariable.Replace("@", "").Replace("prm", "").Replace("_", "").Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                     codigoNormalizado.Equals(v.CodigoVariable.Replace("@", "").Replace("prm", "").Replace("_", ""), StringComparison.OrdinalIgnoreCase)));

            return variable?.Descripcion;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al obtener nombre de género desde catálogo",
                new Dictionary<string, string>
                {
                    { "CodigoGenero", codigoGenero ?? "null" },
                    { "Mensaje", ex.Message }
                });
            return null;
        }
    }

    /// <summary>
    /// Obtiene el nombre del estado civil desde el catálogo usando el código o GUID
    /// </summary>
    private async Task<string?> ObtenerNombreEstadoCivilAsync(
        string? codigoEstadoCivil,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoEstadoCivil))
        {
            return null;
        }

        try
        {
            var catalogo = await _servicioCatalogos.ObtenerCatalogoCompletoAsync("estadosCiviles", cancellationToken);
            if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
            {
                return null;
            }

            // Intentar parsear como GUID primero
            if (Guid.TryParse(codigoEstadoCivil, out var guidEstadoCivil))
            {
                var variablePorGuid = catalogo.Variables
                    .FirstOrDefault(v => v.EstaActiva && v.IdCatalogoDetalles == guidEstadoCivil);
                
                if (variablePorGuid != null)
                {
                    return variablePorGuid.Descripcion;
                }
            }

            // Si no es GUID o no se encontró por GUID, buscar por código
            var codigoNormalizado = codigoEstadoCivil.Trim().ToUpperInvariant();
            
            var variable = catalogo.Variables
                .FirstOrDefault(v => v.EstaActiva && 
                    (v.CodigoVariable.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                     v.CodigoVariable.Replace("@", "").Replace("prm", "").Replace("_", "").Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                     codigoNormalizado.Equals(v.CodigoVariable.Replace("@", "").Replace("prm", "").Replace("_", ""), StringComparison.OrdinalIgnoreCase)));

            return variable?.Descripcion;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al obtener nombre de estado civil desde catálogo",
                new Dictionary<string, string>
                {
                    { "CodigoEstadoCivil", codigoEstadoCivil ?? "null" },
                    { "Mensaje", ex.Message }
                });
            return null;
        }
    }

    /// <summary>
    /// Obtiene el nombre del país de origen desde el catálogo usando el código o GUID
    /// </summary>
    private async Task<string?> ObtenerNombrePaisOrigenAsync(
        string? codigoPaisOrigen,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoPaisOrigen))
        {
            return null;
        }

        try
        {
            var catalogo = await _servicioCatalogos.ObtenerCatalogoCompletoAsync("nacionalidades", cancellationToken);
            if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
            {
                return null;
            }

            // Intentar parsear como GUID primero
            if (Guid.TryParse(codigoPaisOrigen, out var guidPaisOrigen))
            {
                var variablePorGuid = catalogo.Variables
                    .FirstOrDefault(v => v.EstaActiva && v.IdCatalogoDetalles == guidPaisOrigen);
                
                if (variablePorGuid != null)
                {
                    return variablePorGuid.Descripcion;
                }
            }

            // Si no es GUID o no se encontró por GUID, buscar por código
            var codigoNormalizado = codigoPaisOrigen.Trim().ToUpperInvariant();
            
            var variable = catalogo.Variables
                .FirstOrDefault(v => v.EstaActiva && 
                    (v.CodigoVariable.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                     v.CodigoVariable.Replace("@", "").Replace("prm", "").Replace("_", "").Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                     codigoNormalizado.Equals(v.CodigoVariable.Replace("@", "").Replace("prm", "").Replace("_", ""), StringComparison.OrdinalIgnoreCase)));

            return variable?.Descripcion;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al obtener nombre de país de origen desde catálogo",
                new Dictionary<string, string>
                {
                    { "CodigoPaisOrigen", codigoPaisOrigen ?? "null" },
                    { "Mensaje", ex.Message }
                });
            return null;
        }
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
