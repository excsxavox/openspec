using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Dependencias;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Entidades;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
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

    /// <summary>
    /// Códigos de catálogos según Configuraciones/NuevaVenta/formularios (endpoint de cada combobox).
    /// Se intentan estos códigos primero; si el servicio no devuelve datos, se usa el fallback en camelCase.
    /// </summary>
    private static class CodigosCatalogo
    {
        public const string Provincias = "PROVINCIAS";
        public const string Ciudades = "CIUDADES";
        public const string Generos = "GENEROS";
        public const string EstadosCiviles = "ESTADOS_CIVILES";
        public const string Nacionalidades = "NACIONALIDADES";
        /// <summary>Catálogo de países (opcionesSelects.paises); distinto de NACIONALIDADES.</summary>
        public const string Paises = "PAISES";
        public const string TipoContacto = "TIPO_CONTACTO";
        /// <summary>Tipos de dirección (DOMICILIO, LABORAL) para resolver <c>ClienteDireccion.IdCatTipoDireccion</c>.</summary>
        public const string TipoDireccion = "TIPO_DIRECCION";
    }

    private static class ClavesLogging
    {
        public const string NumeroIdentificacion = "NumeroIdentificacion";
        public const string IdCliente = "IdCliente";
    }

    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IContactoRepositorio _contactoRepositorio;
    private readonly IClienteDireccionRepositorio _clienteDireccionRepositorio;
    private readonly IConsultarDatosClientePorSponsorCasoDeUso _consultarDatosClientePorSponsorCasoDeUso;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly IObtenerIdCompaniaUsuarioPort _obtenerIdCompaniaUsuario;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IVentaRepositorio _ventaRepositorio;

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="ConsultarInfoClienteCasoDeUso"/>.
    /// </summary>
    /// <param name="repositorios">Repositorios agrupados para consulta de info cliente.</param>
    /// <param name="consultarDatosClientePorSponsorCasoDeUso">Caso de uso para datos por sponsor.</param>
    /// <param name="servicioCatalogos">Servicio de catálogos.</param>
    /// <param name="obtenerIdCompaniaUsuario">Port para obtener id compañía del usuario.</param>
    /// <param name="loggerEventGrid">Logger.</param>
    /// <param name="ventaRepositorio">Repositorio de ventas para resolver titular y contratante cuando son distintos.</param>
    public ConsultarInfoClienteCasoDeUso(
        RepositoriosInfoCliente repositorios,
        IConsultarDatosClientePorSponsorCasoDeUso consultarDatosClientePorSponsorCasoDeUso,
        IServicioCatalogos servicioCatalogos,
        IObtenerIdCompaniaUsuarioPort obtenerIdCompaniaUsuario,
        ILoggerPort loggerEventGrid,
        IVentaRepositorio ventaRepositorio)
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
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
    }

    /// <summary>
    /// Carga en paralelo los catálogos necesarios. Usa códigos de Configuraciones (PROVINCIAS, CIUDADES, etc.) con fallback a camelCase.
    /// Si un catálogo no existe (ej. NotFound por gRPC), se usa mapa vacío para no fallar.
    /// </summary>
    private async Task<InfoClienteCatalogosHelper.CatalogosParaInfo> CargarCatalogosParaInfoAsync(CancellationToken cancellationToken)
    {
        var tProvincias = ObtenerCatalogoConFallbackAsync(new[] { CodigosCatalogo.Provincias, "provincias" }, cancellationToken);
        var tCiudades = ObtenerCatalogoConFallbackAsync(new[] { CodigosCatalogo.Ciudades, "ciudades" }, cancellationToken);
        var tGeneros = ObtenerCatalogoConFallbackAsync(new[] { CodigosCatalogo.Generos, "generos" }, cancellationToken);
        var tEstadosCiviles = ObtenerCatalogoConFallbackAsync(new[] { CodigosCatalogo.EstadosCiviles, "estadosCiviles", "EstadoCivil" }, cancellationToken);
        var tNacionalidades = ObtenerCatalogoConFallbackAsync(new[] { CodigosCatalogo.Nacionalidades, "nacionalidades" }, cancellationToken);
        var tPaises = ObtenerCatalogoConFallbackAsync(new[] { CodigosCatalogo.Paises, "paises" }, cancellationToken);
        var tTiposContacto = ObtenerCatalogoConFallbackAsync(new[] { CodigosCatalogo.TipoContacto, "tiposContacto" }, cancellationToken);
        var tTipoDireccion = ObtenerCatalogoConFallbackAsync(
            new[] { CodigosCatalogo.TipoDireccion, "tipoDireccion" },
            cancellationToken);

        await Task.WhenAll(
            tProvincias,
            tCiudades,
            tGeneros,
            tEstadosCiviles,
            tNacionalidades,
            tPaises,
            tTiposContacto,
            tTipoDireccion);

        return new InfoClienteCatalogosHelper.CatalogosParaInfo(
            InfoClienteCatalogosHelper.ConstruirMapaDesdeCatalogo(await tProvincias),
            InfoClienteCatalogosHelper.ConstruirMapaDesdeCatalogo(await tCiudades),
            InfoClienteCatalogosHelper.ConstruirMapaDesdeCatalogo(await tGeneros),
            InfoClienteCatalogosHelper.ConstruirMapaDesdeCatalogo(await tEstadosCiviles),
            InfoClienteCatalogosHelper.ConstruirMapaDesdeCatalogo(await tNacionalidades),
            InfoClienteCatalogosHelper.ConstruirMapaDesdeCatalogo(await tPaises),
            InfoClienteCatalogosHelper.ConstruirMapaDesdeCatalogo(await tTiposContacto),
            await tTipoDireccion);
    }

    /// <summary>
    /// Obtiene un catálogo probando varios códigos en orden; devuelve el primero que devuelva datos.
    /// </summary>
    private async Task<CatalogoCompleto?> ObtenerCatalogoConFallbackAsync(string[] codigos, CancellationToken cancellationToken)
    {
        foreach (var codigo in codigos)
        {
            var catalogo = await ObtenerCatalogoSeguroAsync(codigo, cancellationToken);
            if (catalogo?.Variables != null && catalogo.Variables.Count > 0)
            {
                return catalogo;
            }
        }

        return await ObtenerCatalogoSeguroAsync(codigos[0], cancellationToken);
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
    /// Obtiene la descripción de un código desde un catálogo (usa códigos con fallback igual que la carga de opciones).
    /// </summary>
    private async Task<string?> ObtenerDescripcionDesdeCatalogoAsync(
        string codigoCatalogoPrimario,
        string? codigo,
        CancellationToken cancellationToken)
    {
        var codigos = ObtenerCodigosParaCatalogo(codigoCatalogoPrimario);
        var catalogo = await ObtenerCatalogoConFallbackAsync(codigos, cancellationToken);
        return InfoClienteCatalogosHelper.ResolverDescripcionDesdeCatalogo(catalogo, codigo);
    }

    /// <summary>
    /// Devuelve los códigos a intentar para un catálogo (config + fallback camelCase / alternativos).
    /// </summary>
    private static string[] ObtenerCodigosParaCatalogo(string codigoPrimario)
    {
        return codigoPrimario switch
        {
            CodigosCatalogo.Provincias => new[] { CodigosCatalogo.Provincias, "provincias" },
            CodigosCatalogo.Ciudades => new[] { CodigosCatalogo.Ciudades, "ciudades" },
            CodigosCatalogo.Generos => new[] { CodigosCatalogo.Generos, "generos" },
            CodigosCatalogo.EstadosCiviles => new[] { CodigosCatalogo.EstadosCiviles, "estadosCiviles", "EstadoCivil" },
            CodigosCatalogo.Nacionalidades => new[] { CodigosCatalogo.Nacionalidades, "nacionalidades" },
            CodigosCatalogo.Paises => new[] { CodigosCatalogo.Paises, "paises" },
            CodigosCatalogo.TipoContacto => new[] { CodigosCatalogo.TipoContacto, "tiposContacto" },
            _ => new[] { codigoPrimario }
        };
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
            var catalogos = await CargarCatalogosParaInfoAsync(cancellationToken);

            // Obtener información del cliente (direcciones resueltas con catálogo TIPO_DIRECCION cuando IdCatTipoDireccion es GUID).
            var infoCliente = await ObtenerInfoAsync(
                request.NumeroIdentificacion,
                request.IdCliente,
                catalogos.CatalogoTipoDireccion,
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

            // el front debe usar GET .../ficha-cliente/sponsors y GET .../ficha-cliente/datos-por-sponsor por separado.

            // Mapear datos generales y opciones desde mapas en memoria (sin nuevas llamadas a catálogos)
            var datosGenerales = InfoClienteMapeoHelper.MapearDatosGeneralesDesdeMapas(infoCliente, catalogos);
            var opcionesSelects = request.IncluirOpcionesSelects
                ? InfoClienteMapeoHelper.ConstruirOpcionesSelectsDesdeCatalogos(catalogos)
                : null;

            var datosContacto = await ObtenerDatosContactoAsync(infoCliente, request.IdVenta, request.Rol, catalogos.MapaTiposContacto, cancellationToken);

            var respuesta = new ConsultarInfoClienteResponse
            {
                DatosGenerales = datosGenerales,
                DatosContacto = datosContacto,
                DireccionDomicilio = InfoClienteMapeoHelper.MapearDireccionADto(infoCliente.DireccionDomicilio),
                DireccionLaboral = InfoClienteMapeoHelper.MapearDireccionADto(infoCliente.DireccionLaboral),
                DatosPorSponsor = new List<ClientePorSponsorDto>(),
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
                    { ClavesLogging.NumeroIdentificacion, request.NumeroIdentificacion ?? "null" },
                    { ClavesLogging.IdCliente, request.IdCliente?.ToString() ?? "null" },
                    { KeyMensaje, ex.Message }
                });
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<List<ConsultarInfoClientePorCedulaItem>> EjecutarPorCedulaAsync(
        string numeroIdentificacion,
        ConsultarInfoClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        var cedula = numeroIdentificacion?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(cedula))
        {
            return new List<ConsultarInfoClientePorCedulaItem>();
        }

        try
        {
            var intervinientes = await _intervinienteRepositorio.ConsultarTodosAsync(
                new ConsultarIntervinientesFiltros(NumeroIdentificacion: cedula),
                cancellationToken);

            var catalogos = await CargarCatalogosParaInfoAsync(cancellationToken);
            var resultados = new List<ConsultarInfoClientePorCedulaItem>();

            foreach (var interviniente in intervinientes)
            {
                var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(interviniente.IdIntervinientes, cancellationToken);
                if (cliente == null || !cliente.Activo)
                {
                    continue;
                }

                var contactos = await ObtenerContactosAsync(cliente.IdClientes, cancellationToken);
                var direcciones = await ObtenerDireccionesAsync(cliente.IdClientes, cancellationToken);
                var infoCliente = InfoClienteDominioHelper.ConstruirInfoClienteDominio(
                    interviniente,
                    cliente,
                    contactos,
                    direcciones,
                    catalogos.CatalogoTipoDireccion);

                var respuesta = await ConstruirRespuestaDesdeInfoClienteAsync(infoCliente, request, catalogos, cancellationToken);
                resultados.Add(new ConsultarInfoClientePorCedulaItem(cliente.IdClientes, respuesta));
            }

            return resultados;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar información del cliente por cédula",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLogging.NumeroIdentificacion, numeroIdentificacion ?? string.Empty },
                    { KeyMensaje, ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Construye la respuesta de info cliente a partir del dominio ya cargado (evita duplicar lógica de EjecutarAsync).
    /// </summary>
    private async Task<ConsultarInfoClienteResponse> ConstruirRespuestaDesdeInfoClienteAsync(
        InfoClienteDominio infoCliente,
        ConsultarInfoClienteRequest request,
        InfoClienteCatalogosHelper.CatalogosParaInfo catalogos,
        CancellationToken cancellationToken)
    {
        var datosGenerales = InfoClienteMapeoHelper.MapearDatosGeneralesDesdeMapas(infoCliente, catalogos);
        var opcionesSelects = request.IncluirOpcionesSelects
            ? InfoClienteMapeoHelper.ConstruirOpcionesSelectsDesdeCatalogos(catalogos)
            : null;
        var datosContacto = await ObtenerDatosContactoAsync(infoCliente, request.IdVenta, request.Rol, catalogos.MapaTiposContacto, cancellationToken);

        return new ConsultarInfoClienteResponse
        {
            DatosGenerales = datosGenerales,
            DatosContacto = datosContacto,
            DireccionDomicilio = InfoClienteMapeoHelper.MapearDireccionADto(infoCliente.DireccionDomicilio),
            DireccionLaboral = InfoClienteMapeoHelper.MapearDireccionADto(infoCliente.DireccionLaboral),
            DatosPorSponsor = new List<ClientePorSponsorDto>(),
            Sponsors = new List<SponsorConPlanesDto>(),
            OpcionesSelects = opcionesSelects
        };
    }

    /// <summary>
    /// Obtiene información completa del cliente incluyendo datos generales, contactos y direcciones
    /// </summary>
    private async Task<InfoClienteDominio?> ObtenerInfoAsync(
        string? numeroIdentificacion,
        Guid? idCliente,
        CatalogoCompleto? catalogoTipoDireccion,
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

            return InfoClienteDominioHelper.ConstruirInfoClienteDominio(
                interviniente,
                cliente,
                contactos,
                direcciones,
                catalogoTipoDireccion);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener información del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLogging.NumeroIdentificacion, numeroIdentificacion ?? "null" },
                    { ClavesLogging.IdCliente, idCliente?.ToString() ?? "null" },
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
    /// Obtiene los datos de contacto para la respuesta. Si la venta tiene titular y contratante distintos,
    /// devuelve la unión de contactos de ambos con tipoContacto "titular" y "contratante" respectivamente.
    /// </summary>
    private async Task<DatosContactoDto> ObtenerDatosContactoAsync(
        InfoClienteDominio infoCliente,
        Guid? idVenta,
        string? rol,
        IReadOnlyDictionary<string, string>? mapaTiposContacto,
        CancellationToken cancellationToken)
    {
        if (!idVenta.HasValue)
        {
            return InfoClienteContactoMapeoHelper.MapearDatosContacto(infoCliente, mapaTiposContacto, rol);
        }

        var venta = await _ventaRepositorio.ObtenerPorIdAsync(idVenta.Value, cancellationToken);
        if (venta == null || venta.IdClienteTipoTitular == venta.IdClienteTipoContratante)
        {
            return InfoClienteContactoMapeoHelper.MapearDatosContacto(infoCliente, mapaTiposContacto, rol);
        }

        var contactosInfoTitular = await ObtenerContactosInfoPorIdClienteAsync(venta.IdClienteTipoTitular, cancellationToken);
        var contactosInfoContratante = await ObtenerContactosInfoPorIdClienteAsync(venta.IdClienteTipoContratante, cancellationToken);

        var listaTitular = InfoClienteContactoMapeoHelper.MapearContactosConTipo(contactosInfoTitular, "titular");
        var listaContratante = InfoClienteContactoMapeoHelper.MapearContactosConTipo(contactosInfoContratante, "contratante");

        var contactosUnidos = new List<ContactoInfoDto>(listaTitular.Count + listaContratante.Count);
        contactosUnidos.AddRange(listaTitular);
        contactosUnidos.AddRange(listaContratante);

        return new DatosContactoDto { Contactos = contactosUnidos };
    }

    /// <summary>
    /// Obtiene la lista de contactos de dominio (tabla Contactos o fallback Interviniente/Cliente) para un cliente por su ID.
    /// </summary>
    private async Task<List<ContactoInfoDominio>> ObtenerContactosInfoPorIdClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken)
    {
        var (interviniente, cliente) = await ObtenerPorIdClienteAsync(idCliente, cancellationToken);
        if (interviniente == null || cliente == null)
        {
            return new List<ContactoInfoDominio>();
        }

        var contactos = await ObtenerContactosAsync(cliente.IdClientes, cancellationToken);
        return contactos.Count > 0
            ? InfoClienteDominioHelper.ConstruirContactosInfo(contactos)
            : InfoClienteDominioHelper.ConstruirContactosInfoDesdeIntervinienteYCliente(interviniente, cliente);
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
                var idCiudad = InfoClienteUbicacionHelper.ExtraerIdCiudadDesdeUbicacion(d.Ubicacion);
                string ubicacion;

                if (mapaCiudades != null && mapaCiudades.Count > 0)
                {
                    ubicacion = InfoClienteCatalogosHelper.ResolverNombreDesdeMapa(idCiudad, mapaCiudades) ?? string.Empty;
                }
                else
                {
                    var nombreCiudad = await ObtenerDescripcionDesdeCatalogoAsync(CodigosCatalogo.Ciudades, idCiudad, cancellationToken);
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
                    { ClavesLogging.NumeroIdentificacion, numeroIdentificacion },
                    { KeyMensaje, ex.Message }
                });
            return new List<ClientePorSponsorDto>();
        }
    }

    /// <summary>
    /// Obtiene opciones de selects desde catálogos (códigos de Configuraciones con fallback).
    /// </summary>
    private async Task<OpcionesSelectsDto> ObtenerOpcionesSelectsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var tProvincias = ObtenerCatalogoConFallbackAsync(new[] { CodigosCatalogo.Provincias, "provincias" }, cancellationToken);
            var tCiudades = ObtenerCatalogoConFallbackAsync(new[] { CodigosCatalogo.Ciudades, "ciudades" }, cancellationToken);
            var tGeneros = ObtenerCatalogoConFallbackAsync(new[] { CodigosCatalogo.Generos, "generos" }, cancellationToken);
            var tEstadosCiviles = ObtenerCatalogoConFallbackAsync(new[] { CodigosCatalogo.EstadosCiviles, "estadosCiviles", "EstadoCivil" }, cancellationToken);
            var tPaises = ObtenerCatalogoConFallbackAsync(new[] { CodigosCatalogo.Paises, "paises" }, cancellationToken);
            var tTiposContacto = ObtenerCatalogoConFallbackAsync(new[] { CodigosCatalogo.TipoContacto, "tiposContacto" }, cancellationToken);

            await Task.WhenAll(tProvincias, tCiudades, tGeneros, tEstadosCiviles, tPaises, tTiposContacto);

            var provincias = await tProvincias;
            var ciudades = await tCiudades;
            var generos = await tGeneros;
            var estadosCiviles = await tEstadosCiviles;
            var paises = await tPaises;
            var tiposContacto = await tTiposContacto;

            var listaProvincias = InfoClienteCatalogosHelper.FiltrarSoloOpcionesConId(InfoClienteCatalogosHelper.MapearCatalogoAOpciones(provincias));
            var listaCiudades = InfoClienteCatalogosHelper.FiltrarSoloOpcionesConId(InfoClienteCatalogosHelper.MapearCatalogoAOpciones(ciudades));
            var listaGeneros = InfoClienteCatalogosHelper.FiltrarSoloOpcionesConId(InfoClienteCatalogosHelper.MapearCatalogoAOpciones(generos));
            var listaEstadosCiviles = InfoClienteCatalogosHelper.FiltrarSoloOpcionesConId(InfoClienteCatalogosHelper.MapearCatalogoAOpciones(estadosCiviles));
            var listaPaises = InfoClienteCatalogosHelper.FiltrarSoloOpcionesConId(InfoClienteCatalogosHelper.MapearCatalogoAOpciones(paises));
            var listaTiposContacto = InfoClienteCatalogosHelper.FiltrarSoloOpcionesConId(InfoClienteCatalogosHelper.MapearCatalogoAOpciones(tiposContacto));
            if (listaTiposContacto.Count == 0)
            {
                listaTiposContacto = InfoClienteCatalogosHelper.MapearCatalogoAOpciones(tiposContacto);
            }

            return new OpcionesSelectsDto
            {
                Provincias = listaProvincias,
                Ciudades = listaCiudades,
                Parroquias = new List<OpcionSelectDto>(),
                Generos = listaGeneros,
                EstadosCiviles = listaEstadosCiviles,
                Paises = listaPaises,
                TiposContacto = listaTiposContacto,
                TiposTelefono = InfoClienteCatalogosHelper.GenerarTiposTelefono()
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

}
