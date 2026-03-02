using System.Globalization;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Dependencias;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Entidades;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;
using Interviniente = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Interviniente;
using Cliente = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar información completa del cliente.
/// El sponsor (idCompania) se resuelve en el caso de uso vía IObtenerIdCompaniaUsuarioPort, no en el controlador.
/// </summary>
public class ConsultarInfoClienteCasoDeUso : IConsultarInfoClienteCasoDeUso
{
    private const string KeyMensaje = "Mensaje";

    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IContactoRepositorio _contactoRepositorio;
    private readonly IClienteDireccionRepositorio _clienteDireccionRepositorio;
    private readonly IConsultarDatosClientePorSponsorCasoDeUso _consultarDatosClientePorSponsorCasoDeUso;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly IObtenerIdCompaniaUsuarioPort _obtenerIdCompaniaUsuario;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="ConsultarInfoClienteCasoDeUso"/>.
    /// </summary>
    /// <param name="repositorios">Repositorios agrupados para consulta de info cliente.</param>
    /// <param name="consultarDatosClientePorSponsorCasoDeUso">Caso de uso para datos por sponsor.</param>
    /// <param name="servicioCatalogos">Servicio de catálogos.</param>
    /// <param name="obtenerIdCompaniaUsuario">Port para obtener id compañía del usuario.</param>
    /// <param name="loggerEventGrid">Logger.</param>
    public ConsultarInfoClienteCasoDeUso(
        RepositoriosInfoCliente repositorios,
        IConsultarDatosClientePorSponsorCasoDeUso consultarDatosClientePorSponsorCasoDeUso,
        IServicioCatalogos servicioCatalogos,
        IObtenerIdCompaniaUsuarioPort obtenerIdCompaniaUsuario,
        ILoggerPort loggerEventGrid)
    {
        ArgumentNullException.ThrowIfNull(repositorios);
        _intervinienteRepositorio = repositorios.IntervinienteRepositorio;
        _clienteRepositorio = repositorios.ClienteRepositorio;
        _contactoRepositorio = repositorios.ContactoRepositorio;
        _clienteDireccionRepositorio = repositorios.ClienteDireccionRepositorio;
        _consultarDatosClientePorSponsorCasoDeUso = consultarDatosClientePorSponsorCasoDeUso ?? throw new ArgumentNullException(nameof(consultarDatosClientePorSponsorCasoDeUso));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _obtenerIdCompaniaUsuario = obtenerIdCompaniaUsuario ?? throw new ArgumentNullException(nameof(obtenerIdCompaniaUsuario));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Catálogos precargados para evitar múltiples llamadas al servicio (provincias, ciudades, géneros, etc.).
    /// </summary>
    private sealed record CatalogosParaInfo(
        IReadOnlyDictionary<string, string> MapaProvincias,
        IReadOnlyDictionary<string, string> MapaCiudades,
        IReadOnlyDictionary<string, string> MapaGeneros,
        IReadOnlyDictionary<string, string> MapaEstadosCiviles,
        IReadOnlyDictionary<string, string> MapaNacionalidades,
        IReadOnlyDictionary<string, string> MapaTiposContacto);

    /// <summary>
    /// Carga en paralelo los catálogos necesarios. Si un catálogo no existe (ej. NotFound por gRPC), se usa mapa vacío para no fallar.
    /// </summary>
    private async Task<CatalogosParaInfo> CargarCatalogosParaInfoAsync(CancellationToken cancellationToken)
    {
        var tProvincias = ObtenerCatalogoSeguroAsync("provincias", cancellationToken);
        var tCiudades = ObtenerCatalogoSeguroAsync("ciudades", cancellationToken);
        var tGeneros = ObtenerCatalogoSeguroAsync("generos", cancellationToken);
        var tEstadosCiviles = ObtenerCatalogoSeguroAsync("estadosCiviles", cancellationToken);
        var tNacionalidades = ObtenerCatalogoSeguroAsync("nacionalidades", cancellationToken);
        var tTiposContacto = ObtenerCatalogoSeguroAsync("tiposContacto", cancellationToken);

        await Task.WhenAll(tProvincias, tCiudades, tGeneros, tEstadosCiviles, tNacionalidades, tTiposContacto);

        return new CatalogosParaInfo(
            ConstruirMapaDesdeCatalogo(await tProvincias),
            ConstruirMapaDesdeCatalogo(await tCiudades),
            ConstruirMapaDesdeCatalogo(await tGeneros),
            ConstruirMapaDesdeCatalogo(await tEstadosCiviles),
            ConstruirMapaDesdeCatalogo(await tNacionalidades),
            ConstruirMapaDesdeCatalogo(await tTiposContacto));
    }

    /// <summary>
    /// Obtiene un catálogo sin lanzar: devuelve null si el catálogo no existe o falla (ej. NotFound en gRPC).
    /// </summary>
    private async Task<CatalogoCompleto?> ObtenerCatalogoSeguroAsync(string codigo, CancellationToken cancellationToken)
    {
        try
        {
            return await _servicioCatalogos.ObtenerCatalogoCompletoAsync(codigo, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Catálogo no disponible o no encontrado, se usará mapa vacío",
                new Dictionary<string, string>
                {
                    { "CodigoCatalogo", codigo },
                    { KeyMensaje, ex.Message }
                });
            return null;
        }
    }

    /// <summary>
    /// Construye un diccionario id/código -> descripción desde un catálogo (por GUID y por código normalizado).
    /// </summary>
    private static Dictionary<string, string> ConstruirMapaDesdeCatalogo(CatalogoCompleto? catalogo)
    {
        if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
        {
            return new Dictionary<string, string>(0, StringComparer.OrdinalIgnoreCase);
        }

        var comparer = StringComparer.OrdinalIgnoreCase;
        var pares = catalogo.Variables
            .Where(x => x.EstaActiva && !string.IsNullOrWhiteSpace(x.Descripcion))
            .SelectMany(v =>
            {
                var lista = new List<(string Clave, string Valor)>();
                if (v.IdCatalogoDetalles.HasValue && v.IdCatalogoDetalles.Value != Guid.Empty)
                {
                    lista.Add((v.IdCatalogoDetalles.Value.ToString(), v.Descripcion!));
                }

                var codigoNorm = (v.CodigoVariable ?? string.Empty).Trim().ToUpperInvariant()
                    .Replace("@", string.Empty).Replace("prm", string.Empty).Replace("_", string.Empty);
                if (!string.IsNullOrEmpty(codigoNorm))
                {
                    lista.Add((codigoNorm, v.Descripcion!));
                }

                return lista;
            });

        return pares
            .GroupBy(p => p.Clave, comparer)
            .ToDictionary(g => g.Key, g => g.Last().Valor, comparer);
    }

    /// <summary>
    /// Mapea datos generales del dominio a DTO usando mapas de catálogos en memoria (sin llamadas al servicio).
    /// </summary>
    private static DatosGeneralesDto MapearDatosGeneralesDesdeMapas(InfoClienteDominio info, CatalogosParaInfo catalogos)
    {
        var provincia = ResolverNombreDesdeMapa(info.IdCatProvinciaResidencia, catalogos.MapaProvincias);
        var ciudad = ResolverNombreDesdeMapa(info.IdCatCiudadResidencia, catalogos.MapaCiudades);
        var genero = ResolverNombreDesdeMapa(info.IdCatGenero, catalogos.MapaGeneros);
        var estadoCivil = ResolverNombreDesdeMapa(info.IdCatEstadoCivil, catalogos.MapaEstadosCiviles);
        var paisOrigen = ResolverNombreDesdeMapa(info.IdCatNacionalidad, catalogos.MapaNacionalidades);

        return new DatosGeneralesDto
        {
            Nombres = info.Nombres ?? string.Empty,
            Apellidos = info.Apellidos ?? string.Empty,
            IdProvincia = info.IdCatProvinciaResidencia ?? string.Empty,
            Provincia = provincia ?? string.Empty,
            IdCiudad = info.IdCatCiudadResidencia ?? string.Empty,
            Ciudad = ciudad ?? string.Empty,
            Parroquia = null,
            IdGenero = info.IdCatGenero ?? string.Empty,
            Genero = genero ?? string.Empty,
            FechaNacimiento = info.FechaNacimiento?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? string.Empty,
            IdEstadoCivil = info.IdCatEstadoCivil ?? string.Empty,
            EstadoCivil = estadoCivil ?? string.Empty,
            Identificacion = info.NumeroIdentificacion ?? string.Empty,
            FechaFallecimiento = string.Empty,
            IdPaisOrigen = info.IdCatNacionalidad ?? string.Empty,
            PaisOrigen = paisOrigen ?? string.Empty,
            NumeroHijos = "0"
        };
    }

    private static string? ResolverNombreDesdeMapa(string? codigo, IReadOnlyDictionary<string, string> mapa)
    {
        if (string.IsNullOrWhiteSpace(codigo) || mapa.Count == 0)
        {
            return null;
        }

        if (mapa.TryGetValue(codigo.Trim(), out var desc))
        {
            return desc;
        }

        var codigoNorm = codigo.Trim().ToUpperInvariant()
            .Replace("@", string.Empty).Replace("prm", string.Empty).Replace("_", string.Empty);
        return mapa.TryGetValue(codigoNorm, out var d) ? d : null;
    }

    /// <summary>
    /// Construye las opciones de selects desde los catálogos ya cargados (sin nuevas llamadas al servicio).
    /// </summary>
    private static OpcionesSelectsDto ConstruirOpcionesSelectsDesdeCatalogos(CatalogosParaInfo catalogos)
    {
        return new OpcionesSelectsDto
        {
            Provincias = MapearMapaAOpciones(catalogos.MapaProvincias),
            Ciudades = new List<OpcionSelectDto>(),
            Parroquias = new List<OpcionSelectDto>(),
            Generos = MapearMapaAOpciones(catalogos.MapaGeneros),
            EstadosCiviles = MapearMapaAOpciones(catalogos.MapaEstadosCiviles),
            Paises = MapearMapaAOpciones(catalogos.MapaNacionalidades),
            TiposContacto = MapearMapaAOpciones(catalogos.MapaTiposContacto),
            TiposTelefono = GenerarTiposTelefono()
        };
    }

    /// <summary>
    /// Mapea una dirección de dominio a DTO (o vacía si es null).
    /// </summary>
    private static DireccionDto MapearDireccionADto(DireccionDominio? direccion)
    {
        if (direccion == null)
        {
            return new DireccionDto();
        }

        return new DireccionDto
        {
            CallePrincipal = direccion.CallePrincipal ?? string.Empty,
            CalleSecundaria = direccion.CalleSecundaria ?? string.Empty,
            NumeroCasa = direccion.NumeroCasa ?? string.Empty,
            Sector = direccion.Sector ?? string.Empty,
            Referencia = direccion.Referencia ?? string.Empty
        };
    }

    private static List<OpcionSelectDto> MapearMapaAOpciones(IReadOnlyDictionary<string, string> mapa)
    {
        return mapa
            .Where(kv => !string.IsNullOrWhiteSpace(kv.Key) && !kv.Key.Equals(kv.Value, StringComparison.OrdinalIgnoreCase))
            .Select(kv => new OpcionSelectDto
            {
                Value = kv.Key.ToLowerInvariant().Replace("@", string.Empty).Replace("prm", string.Empty),
                Label = kv.Value
            })
            .DistinctBy(o => o.Value)
            .ToList();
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
            // Obtener información del cliente desde los repositorios
            var infoCliente = await ObtenerInfoAsync(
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

            // Resolver sponsor y cargar todos los catálogos necesarios en una sola ronda (en paralelo)
            var idCompania = await _obtenerIdCompaniaUsuario.ObtenerAsync(cancellationToken);
            var idSponsorFiltro = request.IdSponsor ?? idCompania;

            var catalogos = await CargarCatalogosParaInfoAsync(cancellationToken);

            // Datos por sponsor usando mapa de ciudades en memoria (evita N+1 de ObtenerNombreCiudadAsync)
            var datosPorSponsor = await ObtenerDatosPorSponsorAsync(
                infoCliente.NumeroIdentificacion,
                idSponsorFiltro,
                catalogos.MapaCiudades,
                cancellationToken);

            // Mapear datos generales y opciones desde mapas en memoria (sin nuevas llamadas a catálogos)
            var datosGenerales = MapearDatosGeneralesDesdeMapas(infoCliente, catalogos);
            var opcionesSelects = request.IncluirOpcionesSelects
                ? ConstruirOpcionesSelectsDesdeCatalogos(catalogos)
                : null;

            var respuesta = new ConsultarInfoClienteResponse
            {
                DatosGenerales = datosGenerales,
                DatosContacto = MapearDatosContacto(infoCliente),
                DireccionDomicilio = MapearDireccionADto(infoCliente.DireccionDomicilio),
                DireccionLaboral = MapearDireccionADto(infoCliente.DireccionLaboral),
                DatosPorSponsor = datosPorSponsor,
                Sponsors = new List<SponsorConPlanesDto>(),
                OpcionesSelects = opcionesSelects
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
                    { KeyMensaje, ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Obtiene información completa del cliente incluyendo datos generales, contactos y direcciones
    /// </summary>
    private async Task<InfoClienteDominio?> ObtenerInfoAsync(
        string? numeroIdentificacion,
        Guid? idCliente,
        CancellationToken cancellationToken)
    {
        try
        {
            var (interviniente, cliente) = await ObtenerIntervinienteYClienteAsync(
                numeroIdentificacion, idCliente, cancellationToken);

            if (interviniente == null || cliente == null)
            {
                return null;
            }

            var contactos = await ObtenerContactosAsync(cliente.IdClientes, cancellationToken);
            var direcciones = await ObtenerDireccionesAsync(cliente.IdClientes, cancellationToken);

            return ConstruirInfoClienteDominio(interviniente, cliente, contactos, direcciones);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener información del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { "NumeroIdentificacion", numeroIdentificacion ?? "null" },
                    { "IdCliente", idCliente?.ToString() ?? "null" },
                    { KeyMensaje, ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Obtiene el interviniente y cliente según los parámetros proporcionados
    /// </summary>
    private async Task<(Interviniente? Interviniente, Cliente.Dominio.Entidades.Cliente? Cliente)> ObtenerIntervinienteYClienteAsync(
        string? numeroIdentificacion,
        Guid? idCliente,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(numeroIdentificacion))
        {
            return await ObtenerPorNumeroIdentificacionAsync(numeroIdentificacion, cancellationToken);
        }

        if (idCliente.HasValue)
        {
            return await ObtenerPorIdClienteAsync(idCliente.Value, cancellationToken);
        }

        return (null, null);
    }

    /// <summary>
    /// Obtiene interviniente y cliente por número de identificación
    /// </summary>
    private async Task<(Interviniente? Interviniente, Cliente.Dominio.Entidades.Cliente? Cliente)> ObtenerPorNumeroIdentificacionAsync(
        string numeroIdentificacion,
        CancellationToken cancellationToken)
    {
        var interviniente = await _intervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
            numeroIdentificacion.Trim(), cancellationToken);

        if (interviniente == null || !interviniente.Activo)
        {
            return (null, null);
        }

        var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
            interviniente.IdIntervinientes, cancellationToken);

        if (cliente == null || !cliente.Activo)
        {
            return (null, null);
        }

        return (interviniente, cliente);
    }

    /// <summary>
    /// Obtiene interviniente y cliente por ID de cliente
    /// </summary>
    private async Task<(Interviniente? Interviniente, Cliente.Dominio.Entidades.Cliente? Cliente)> ObtenerPorIdClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken)
    {
        var cliente = await _clienteRepositorio.ObtenerPorIdAsync(idCliente, cancellationToken);

        if (cliente == null || !cliente.Activo)
        {
            return (null, null);
        }

        var interviniente = await _intervinienteRepositorio.ObtenerPorIdAsync(
            cliente.IdIntervinientes, cancellationToken);

        return (interviniente, cliente);
    }

    /// <summary>
    /// Obtiene los contactos activos del cliente
    /// </summary>
    private async Task<List<Contacto>> ObtenerContactosAsync(
        Guid idCliente,
        CancellationToken cancellationToken)
    {
        var contactos = await _contactoRepositorio.ConsultarTodosAsync(
            idCliente,
            new ConsultarContactosFiltros(),
            cancellationToken);

        return contactos.Where(c => c.Activo).ToList();
    }

    /// <summary>
    /// Obtiene las direcciones activas del cliente
    /// </summary>
    private async Task<List<ClienteDireccion>> ObtenerDireccionesAsync(
        Guid idCliente,
        CancellationToken cancellationToken)
    {
        return await _clienteDireccionRepositorio.ConsultarActivasPorClienteAsync(
            idCliente,
            cancellationToken);
    }

    /// <summary>
    /// Construye el objeto InfoClienteDominio desde las entidades obtenidas
    /// </summary>
    private static InfoClienteDominio ConstruirInfoClienteDominio(
        Interviniente interviniente,
        Cliente.Dominio.Entidades.Cliente cliente,
        List<Contacto> contactos,
        List<ClienteDireccion> direcciones)
    {
        var direccionDomicilio = ObtenerDireccionPorTipo(direcciones, "RESIDENCIA", "DOMICILIO");
        var direccionLaboral = ObtenerDireccionPorTipo(direcciones, "TRABAJO", "LABORAL");

        return new InfoClienteDominio
        {
            IdInterviniente = interviniente.IdIntervinientes,
            Nombres = interviniente.Nombres,
            Apellidos = interviniente.Apellidos,
            NumeroIdentificacion = interviniente.NumeroIdentificacion ?? string.Empty,
            IdCatProvincia = interviniente.IdCatProvincia ?? string.Empty,
            IdCatCiudad = interviniente.IdCatCiudad ?? string.Empty,
            CorreoElectronico = interviniente.CorreoElectronico,
            IdCliente = cliente.IdClientes,
            IdCatGenero = cliente.IdCatGenero ?? string.Empty,
            IdCatEstadoCivil = cliente.IdCatEstadoCivil ?? string.Empty,
            IdCatNacionalidad = cliente.IdCatNacionalidad ?? string.Empty,
            IdCatProvinciaNacimiento = cliente.IdCatProvinciaNacimiento ?? string.Empty,
            FechaNacimiento = cliente.FechaNacimiento,
            IdCatProvinciaResidencia = cliente.IdCatProvinciaResidencia ?? string.Empty,
            IdCatCiudadResidencia = cliente.IdCatCiudadResidencia ?? string.Empty,
            IdCatProvinciaTrabajo = cliente.IdCatProvinciaTrabajo,
            IdCatCiudadTrabajo = cliente.IdCatCiudadTrabajo,
            Contactos = ConstruirContactosInfo(contactos),
            DireccionDomicilio = ConstruirDireccionDominio(direccionDomicilio),
            DireccionLaboral = ConstruirDireccionDominio(direccionLaboral)
        };
    }

    /// <summary>
    /// Obtiene una dirección por tipo (busca por palabras clave)
    /// </summary>
    private static ClienteDireccion? ObtenerDireccionPorTipo(
        List<ClienteDireccion> direcciones,
        params string[] tipos)
    {
        return direcciones.FirstOrDefault(d =>
            tipos.Any(tipo => d.IdCatTipoDireccion.Contains(tipo, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// Construye la lista de ContactoInfoDominio desde los contactos
    /// </summary>
    private static List<ContactoInfoDominio> ConstruirContactosInfo(List<Contacto> contactos)
    {
        return contactos.Select(c =>
        {
            var (telefono1, telefono2, telefono3) = TelefonosJsonHelper.ParsearTelefonos(c.Telefonos);
            return new ContactoInfoDominio
            {
                IdContacto = c.IdContactos,
                IdCatTipoContacto = c.IdCatTipoContacto,
                Telefono = telefono1 ?? string.Empty,
                Telefono2 = telefono2,
                Telefono3 = telefono3
            };
        }).ToList();
    }

    /// <summary>
    /// Construye un DireccionDominio desde ClienteDireccion
    /// </summary>
    private static DireccionDominio? ConstruirDireccionDominio(ClienteDireccion? direccion)
    {
        if (direccion == null)
        {
            return null;
        }

        return new DireccionDominio
        {
            CallePrincipal = direccion.CallePrincipal,
            CalleSecundaria = direccion.CalleSecundaria,
            NumeroCasa = direccion.NumeroCasa,
            Sector = direccion.Sector,
            Referencia = direccion.Referencia
        };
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
    /// Obtiene datos por sponsor usando el caso de uso (mismo flujo que ventas/consultar).
    /// Si se pasa <paramref name="mapaCiudades"/>, se resuelve la ubicación desde el mapa (evita N+1).
    /// </summary>
    /// <param name="numeroIdentificacion">Número de identificación del cliente.</param>
    /// <param name="idSponsor">ID de sponsor para filtrar (opcional). IdCompania del token o request.</param>
    /// <param name="mapaCiudades">Mapa id/código ciudad -> nombre; si no es null, se usa en lugar de llamar al servicio por cada ítem.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    private async Task<List<ClientePorSponsorDto>> ObtenerDatosPorSponsorAsync(
        string numeroIdentificacion,
        Guid? idSponsor,
        IReadOnlyDictionary<string, string>? mapaCiudades,
        CancellationToken cancellationToken)
    {
        try
        {
            var request = new ConsultarDatosClientePorSponsorRequest
            {
                NumeroIdentificacion = numeroIdentificacion,
                IdSponsor = idSponsor
            };

            var response = await _consultarDatosClientePorSponsorCasoDeUso.EjecutarAsync(request, cancellationToken);

            var resultados = new List<ClientePorSponsorDto>();

            foreach (var d in response.ClientesPorSponsor)
            {
                var idCiudad = ExtraerIdCiudadDesdeUbicacion(d.Ubicacion);
                string ubicacion;

                if (mapaCiudades != null && mapaCiudades.Count > 0)
                {
                    ubicacion = ResolverNombreDesdeMapa(idCiudad, mapaCiudades) ?? string.Empty;
                }
                else
                {
                    var nombreCiudad = await ObtenerNombreCiudadAsync(idCiudad, cancellationToken);
                    ubicacion = !string.IsNullOrWhiteSpace(nombreCiudad) ? nombreCiudad : string.Empty;
                }

                resultados.Add(new ClientePorSponsorDto
                {
                    Id = d.Id,
                    Nombre = d.Nombre,
                    Identificacion = d.Identificacion,
                    Ubicacion = ubicacion,
                    IdUbicacion = idCiudad ?? string.Empty,
                    Email = d.Email,
                    Contactos = d.Contactos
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
                    { KeyMensaje, ex.Message }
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
                    { KeyMensaje, ex.Message }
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
        catch (Exception ex)
        {
            _loggerEventGrid.Error($"Error al obtener catálogo '{codigo}' desde el servicio", ex);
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
                    { KeyMensaje, ex.Message }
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
                    { KeyMensaje, ex.Message }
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
                    { KeyMensaje, ex.Message }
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
                    { KeyMensaje, ex.Message }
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
                    { KeyMensaje, ex.Message }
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
