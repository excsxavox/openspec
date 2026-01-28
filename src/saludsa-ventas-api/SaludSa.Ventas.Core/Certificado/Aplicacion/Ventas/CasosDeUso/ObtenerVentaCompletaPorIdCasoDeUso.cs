using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using System.Text.Json;
using EntidadesCliente = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para obtener una venta completa por ID con todas sus relaciones
/// Incluye documentos, inmuebles, titular y métodos de pago
/// </summary>
public class ObtenerVentaCompletaPorIdCasoDeUso
{
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly ConsultarDocumentosCasoDeUso _consultarDocumentosCasoDeUso;
    private readonly IInmuebleRepositorio _inmuebleRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IMetodoPagoClienteRepositorio _metodoPagoClienteRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    private const string ClaveIdVentas = "IdVentas";

    public ObtenerVentaCompletaPorIdCasoDeUso(
        IVentaRepositorio ventaRepositorio,
        ConsultarDocumentosCasoDeUso consultarDocumentosCasoDeUso,
        IInmuebleRepositorio inmuebleRepositorio,
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        IMetodoPagoClienteRepositorio metodoPagoClienteRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _consultarDocumentosCasoDeUso = consultarDocumentosCasoDeUso ?? throw new ArgumentNullException(nameof(consultarDocumentosCasoDeUso));
        _inmuebleRepositorio = inmuebleRepositorio ?? throw new ArgumentNullException(nameof(inmuebleRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _metodoPagoClienteRepositorio = metodoPagoClienteRepositorio ?? throw new ArgumentNullException(nameof(metodoPagoClienteRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la obtención de una venta completa por ID con todas sus relaciones
    /// </summary>
    public async Task<Resultado<VentaCompletaDto>> EjecutarAsync(
        Guid idVentas,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener la venta por ID
            var venta = await _ventaRepositorio.ObtenerPorIdAsync(idVentas, cancellationToken);

            if (venta == null)
            {
                return Resultado<VentaCompletaDto>.Fallo(
                    $"No se encontró la venta con ID {idVentas}");
            }

            // Mapear la entidad a DTO
            var ventaDto = MapearADto(venta);

            // Cargar todas las relaciones
            var documentos = await CargarDocumentosAsync(idVentas, cancellationToken);
            var inmuebles = await CargarInmueblesAsync(idVentas, cancellationToken);
            var titular = await CargarTitularAsync(ventaDto.IdClienteTipoTitular, cancellationToken);
            var contratante = await CargarContratanteAsync(ventaDto.IdClienteTipoContratante, cancellationToken);
            var facturacion = await CargarFacturacionAsync(ventaDto.IdIntervinienteTipoFacturacion, cancellationToken);
            // Convertir List<Guid>? a JSON string para CargarMetodosPagoAsync
            var idMetodosPagoJson = ventaDto.IdMetodosPago != null ? JsonSerializer.Serialize(ventaDto.IdMetodosPago) : null;
            var metodosPago = await CargarMetodosPagoAsync(idMetodosPagoJson, ventaDto.IdClienteTipoContratante, ventaDto.IdVentas, cancellationToken);

            // Construir la venta completa
            var ventaCompleta = new VentaCompletaDto(
                Venta: ventaDto,
                Titular: titular,
                Contratante: contratante,
                Facturacion: facturacion,
                MetodosPago: metodosPago,
                Documentos: documentos,
                Inmuebles: inmuebles);

            return Resultado<VentaCompletaDto>.Exito(ventaCompleta);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener venta completa por ID",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveIdVentas, idVentas.ToString() },
                    { "Mensaje", ex.Message }
                });
            return Resultado<VentaCompletaDto>.Fallo(
                $"Error al obtener venta completa: {ex.Message}");
        }
    }

    /// <summary>
    /// Mapea una entidad Venta a VentaDto
    /// </summary>
    private static VentaDto MapearADto(Certificado.Entidades.Venta venta)
    {
        return new VentaDto(
            IdVentas: venta.IdVentas,
            IdVentasPadre: venta.IdVentasPadre,
            IdCompania: venta.IdCompania,
            IdClienteTipoContratante: venta.IdClienteTipoContratante,
            IdClienteTipoTitular: venta.IdClienteTipoTitular,
            IdIntervinienteTipoFacturacion: venta.IdIntervinienteTipoFacturacion,
            IdIntervinienteEmpresa: venta.IdIntervinienteEmpresa,
            IdGrupoProducto: venta.IdGrupoProducto,
            IdProducto: venta.IdProducto,
            IdPlan: venta.IdPlan,
            IdCatPeriodicidadPago: venta.IdCatPeriodicidadPago,
            Monto: venta.Monto,
            IdMetodosPago: ParsearIdMetodosPago(venta.IdMetodosPago), // Parsear JSON string a List<Guid>?
            IdCatEtapa: venta.IdCatEtapa,
            IdCatEstado: venta.IdCatEstado,
            IdCatTipoVenta: venta.IdCatTipoVenta,
            IdVendedor: venta.IdVendedor,
            IdJerarquiaZona: venta.IdJerarquiaZona,
            IdLugar: venta.IdLugar,
            FechaVenta: venta.FechaVenta,
            Activo: venta.Activo,
            FechaCreacion: venta.FechaCreacion,
            FechaModificacion: venta.FechaModificacion,
            FechaEliminacion: venta.FechaEliminacion,
            UsuarioCreacion: venta.UsuarioCreacion,
            UsuarioModificacion: venta.UsuarioModificacion,
            UsuarioEliminacion: venta.UsuarioEliminacion);
    }

    /// <summary>
    /// Carga los documentos de una venta
    /// </summary>
    private async Task<List<DocumentoDto>> CargarDocumentosAsync(
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        return await EjecutarConManejoErrorAsync(
            async () =>
            {
                var documentosRequest = new ConsultarDocumentosRequest(
                    IdVentas: idVentas,
                    IdCatTipoDocumento: null,
                    IdCatEstadoDocumento: null,
                    NumeroCertificado: null,
                    IdGeneradoPorUsuario: null,
                    FechaGeneracionDesde: null,
                    FechaGeneracionHasta: null);

                var respuestaDocumentos = await _consultarDocumentosCasoDeUso.EjecutarAsync(
                    documentosRequest,
                    pagina: null,
                    tamanoPagina: null,
                    cancellationToken);

                return respuestaDocumentos.Datos ?? new List<DocumentoDto>();
            },
            "cargar documentos de la venta",
            new Dictionary<string, string> { { ClaveIdVentas, idVentas.ToString() } },
            defaultValue: new List<DocumentoDto>());
    }

    /// <summary>
    /// Carga los inmuebles de una venta
    /// </summary>
    private async Task<List<InmuebleDto>> CargarInmueblesAsync(
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        return await EjecutarConManejoErrorAsync(
            async () =>
            {
                var inmueblesEntidades = await _inmuebleRepositorio.ObtenerTodosPorIdVentasAsync(
                    idVentas,
                    cancellationToken);

                return inmueblesEntidades.Select(ConvertirInmuebleADto).ToList();
            },
            "cargar inmuebles de la venta",
            new Dictionary<string, string> { { ClaveIdVentas, idVentas.ToString() } },
            defaultValue: new List<InmuebleDto>());
    }

    /// <summary>
    /// Convierte una entidad Inmueble a DTO
    /// </summary>
    private static InmuebleDto ConvertirInmuebleADto(Certificado.Entidades.Inmueble inmueble)
    {
        return new InmuebleDto(
            IdInmuebles: inmueble.IdInmuebles,
            IdVentas: inmueble.IdVentas,
            IdCatTipoBien: inmueble.IdCatTipoBien,
            IdCatProvincia: inmueble.IdCatProvincia,
            IdCatCiudad: inmueble.IdCatCiudad,
            CallePrincipal: inmueble.CallePrincipal,
            CalleSecundaria: inmueble.CalleSecundaria,
            Sector: inmueble.Sector,
            NombreConjunto: inmueble.NombreConjunto,
            NumeroManzana: inmueble.NumeroManzana,
            NumeroCasa: inmueble.NumeroCasa,
            AnioConstruccion: inmueble.AnioConstruccion,
            NumeroPisos: inmueble.NumeroPisos,
            DistanciaMarMetros: inmueble.DistanciaMarMetros,
            EsRegionInsular: inmueble.EsRegionInsular,
            EsZonaUrbana: inmueble.EsZonaUrbana,
            CumpleValidaciones: inmueble.CumpleValidaciones,
            Observaciones: inmueble.Observaciones,
            DetalleEstructura: inmueble.DetalleEstructura,
            Activo: inmueble.Activo,
            FechaCreacion: inmueble.FechaCreacion,
            FechaModificacion: inmueble.FechaModificacion,
            FechaEliminacion: inmueble.FechaEliminacion,
            UsuarioCreacion: inmueble.UsuarioCreacion,
            UsuarioModificacion: inmueble.UsuarioModificacion,
            UsuarioEliminacion: inmueble.UsuarioEliminacion);
    }

    /// <summary>
    /// Carga la información del titular
    /// </summary>
    private async Task<TitularDto?> CargarTitularAsync(
        Guid idClienteTitular,
        CancellationToken cancellationToken)
    {
        return await EjecutarConManejoErrorAsync(
            async () =>
            {
                var clienteTitular = await _clienteRepositorio.ObtenerPorIdAsync(
                    idClienteTitular,
                    cancellationToken);

                if (clienteTitular == null)
                    return null;

                var intervinienteTitular = await _intervinienteRepositorio.ObtenerPorIdAsync(
                    clienteTitular.IdIntervinientes,
                    cancellationToken);

                if (intervinienteTitular == null)
                    return null;

                var nombreCompleto = ConstruirNombreCompleto(intervinienteTitular);

                return new TitularDto(
                    IdClientes: clienteTitular.IdClientes,
                    IdIntervinientes: intervinienteTitular.IdIntervinientes,
                    NumeroIdentificacion: intervinienteTitular.NumeroIdentificacion,
                    TipoIdentificacion: intervinienteTitular.IdCatTipoIdentificacion,
                    Nombres: intervinienteTitular.Nombres,
                    Apellidos: intervinienteTitular.Apellidos,
                    NombreCompleto: nombreCompleto,
                    CorreoElectronico: intervinienteTitular.CorreoElectronico,
                    Telefono: intervinienteTitular.Telefono,
                    Celular: intervinienteTitular.Celular,
                    // Datos del cliente
                    IdCatGenero: clienteTitular.IdCatGenero,
                    IdCatEstadoCivil: clienteTitular.IdCatEstadoCivil,
                    IdCatNacionalidad: clienteTitular.IdCatNacionalidad,
                    IdCatProvinciaNacimiento: clienteTitular.IdCatProvinciaNacimiento,
                    FechaNacimiento: clienteTitular.FechaNacimiento,
                    IdCatProvinciaResidencia: clienteTitular.IdCatProvinciaResidencia,
                    IdCatCiudadResidencia: clienteTitular.IdCatCiudadResidencia,
                    IdCatOcupacion: clienteTitular.IdCatOcupacion,
                    NombreEmpresaTrabajo: clienteTitular.NombreEmpresaTrabajo,
                    IdCatProvinciaTrabajo: clienteTitular.IdCatProvinciaTrabajo,
                    IdCatCiudadTrabajo: clienteTitular.IdCatCiudadTrabajo,
                    TelefonoTrabajo: clienteTitular.TelefonoTrabajo,
                    // Datos adicionales del interviniente
                    IdCatProvincia: intervinienteTitular.IdCatProvincia,
                    IdCatCiudad: intervinienteTitular.IdCatCiudad,
                    Direccion: intervinienteTitular.Direccion);
            },
            "cargar titular de la venta",
            new Dictionary<string, string> { { "IdClienteTitular", idClienteTitular.ToString() } },
            defaultValue: null);
    }

    /// <summary>
    /// Carga la información del contratante
    /// </summary>
    private async Task<ContratanteDto?> CargarContratanteAsync(
        Guid idClienteContratante,
        CancellationToken cancellationToken)
    {
        return await EjecutarConManejoErrorAsync(
            async () =>
            {
                var clienteContratante = await _clienteRepositorio.ObtenerPorIdAsync(
                    idClienteContratante,
                    cancellationToken);

                if (clienteContratante == null)
                    return null;

                var intervinienteContratante = await _intervinienteRepositorio.ObtenerPorIdAsync(
                    clienteContratante.IdIntervinientes,
                    cancellationToken);

                if (intervinienteContratante == null)
                    return null;

                var nombreCompleto = ConstruirNombreCompleto(intervinienteContratante);

                return new ContratanteDto(
                    IdClientes: clienteContratante.IdClientes,
                    IdIntervinientes: intervinienteContratante.IdIntervinientes,
                    NumeroIdentificacion: intervinienteContratante.NumeroIdentificacion,
                    TipoIdentificacion: intervinienteContratante.IdCatTipoIdentificacion,
                    Nombres: intervinienteContratante.Nombres,
                    Apellidos: intervinienteContratante.Apellidos,
                    NombreCompleto: nombreCompleto,
                    RazonSocial: intervinienteContratante.RazonSocial,
                    CorreoElectronico: intervinienteContratante.CorreoElectronico,
                    Telefono: intervinienteContratante.Telefono,
                    Celular: intervinienteContratante.Celular,
                    // Datos del cliente
                    IdCatGenero: clienteContratante.IdCatGenero,
                    IdCatEstadoCivil: clienteContratante.IdCatEstadoCivil,
                    IdCatNacionalidad: clienteContratante.IdCatNacionalidad,
                    IdCatProvinciaNacimiento: clienteContratante.IdCatProvinciaNacimiento,
                    FechaNacimiento: clienteContratante.FechaNacimiento,
                    IdCatProvinciaResidencia: clienteContratante.IdCatProvinciaResidencia,
                    IdCatCiudadResidencia: clienteContratante.IdCatCiudadResidencia,
                    IdCatOcupacion: clienteContratante.IdCatOcupacion,
                    NombreEmpresaTrabajo: clienteContratante.NombreEmpresaTrabajo,
                    IdCatProvinciaTrabajo: clienteContratante.IdCatProvinciaTrabajo,
                    IdCatCiudadTrabajo: clienteContratante.IdCatCiudadTrabajo,
                    TelefonoTrabajo: clienteContratante.TelefonoTrabajo,
                    // Datos adicionales del interviniente
                    IdCatProvincia: intervinienteContratante.IdCatProvincia,
                    IdCatCiudad: intervinienteContratante.IdCatCiudad,
                    Direccion: intervinienteContratante.Direccion);
            },
            "cargar contratante de la venta",
            new Dictionary<string, string> { { "IdClienteContratante", idClienteContratante.ToString() } },
            defaultValue: null);
    }

    /// <summary>
    /// Carga la información del facturador
    /// </summary>
    private async Task<FacturacionDto?> CargarFacturacionAsync(
        Guid idIntervinienteFacturacion,
        CancellationToken cancellationToken)
    {
        return await EjecutarConManejoErrorAsync(
            async () =>
            {
                var intervinienteFacturacion = await _intervinienteRepositorio.ObtenerPorIdAsync(
                    idIntervinienteFacturacion,
                    cancellationToken);

                if (intervinienteFacturacion == null)
                    return null;

                var nombreCompleto = ConstruirNombreCompleto(intervinienteFacturacion);

                return new FacturacionDto(
                    IdIntervinientes: intervinienteFacturacion.IdIntervinientes,
                    NumeroIdentificacion: intervinienteFacturacion.NumeroIdentificacion,
                    TipoIdentificacion: intervinienteFacturacion.IdCatTipoIdentificacion,
                    Nombres: intervinienteFacturacion.Nombres,
                    Apellidos: intervinienteFacturacion.Apellidos,
                    NombreCompleto: nombreCompleto,
                    RazonSocial: intervinienteFacturacion.RazonSocial,
                    CorreoElectronico: intervinienteFacturacion.CorreoElectronico,
                    Telefono: intervinienteFacturacion.Telefono,
                    Celular: intervinienteFacturacion.Celular);
            },
            "cargar facturacion de la venta",
            new Dictionary<string, string> { { "IdIntervinienteFacturacion", idIntervinienteFacturacion.ToString() } },
            defaultValue: null);
    }

    /// <summary>
    /// Ejecuta una operación asíncrona con manejo de errores consistente
    /// </summary>
    private async Task<T> EjecutarConManejoErrorAsync<T>(
        Func<Task<T>> operacion,
        string descripcionOperacion,
        Dictionary<string, string> datosLog,
        T defaultValue)
    {
        try
        {
            return await operacion();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                $"Error al {descripcionOperacion}",
                ex,
                datosLog);
            return defaultValue;
        }
    }

    /// <summary>
    /// Carga los métodos de pago de la venta desde la tabla de Clientes
    /// </summary>
    private async Task<List<MetodoPagoDto>> CargarMetodosPagoAsync(
        string? idMetodosPagoJson,
        Guid idCliente,
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        return await EjecutarConManejoErrorAsync(
            async () =>
            {
                var metodosPago = new List<MetodoPagoDto>();

                // Si no hay métodos de pago guardados, retornar lista vacía
                if (string.IsNullOrWhiteSpace(idMetodosPagoJson) || idMetodosPagoJson == "[]")
                {
                    return metodosPago;
                }

                try
                {
                    // Parsear el JSON con los IDs de métodos de pago
                    var idsMetodosPago = JsonSerializer.Deserialize<List<Guid>>(idMetodosPagoJson);

                    if (idsMetodosPago == null || idsMetodosPago.Count == 0)
                    {
                        return metodosPago;
                    }

                    // Cargar cada método de pago desde la tabla de Clientes
                    foreach (var idMetodoPago in idsMetodosPago)
                    {
                        var metodoPagoCliente = await _metodoPagoClienteRepositorio
                            .ObtenerPorIdAsync(idMetodoPago, cancellationToken);

                        if (metodoPagoCliente != null && metodoPagoCliente.Activo)
                        {
                            // Convertir el método de pago del cliente al DTO
                            var metodoPagoDto = ConvertirMetodoPagoClienteADto(metodoPagoCliente, idVentas);
                            metodosPago.Add(metodoPagoDto);
                        }
                    }
                }
                catch (JsonException ex)
                {
                    _loggerEventGrid.Error(
                        "Error al deserializar métodos de pago",
                        ex,
                        new Dictionary<string, string>
                        {
                            { "IdCliente", idCliente.ToString() },
                            { "IdMetodosPagoJson", idMetodosPagoJson }
                        });
                }

                return metodosPago;
            },
            "cargar métodos de pago de la venta",
            new Dictionary<string, string> 
            { 
                { "IdCliente", idCliente.ToString() },
                { ClaveIdVentas, idVentas.ToString() },
                { "IdMetodosPagoJson", idMetodosPagoJson ?? "null" }
            },
            defaultValue: new List<MetodoPagoDto>());
    }

    /// <summary>
    /// Convierte un método de pago del cliente a DTO
    /// Nota: La información específica está en JSON y requiere procesamiento adicional
    /// </summary>
    private static MetodoPagoDto ConvertirMetodoPagoClienteADto(EntidadesCliente.MetodoPagoCliente metodoPagoCliente, Guid idVentas)
    {
        return new MetodoPagoDto
        {
            IdMetodosPago = metodoPagoCliente.IdMetodosPago,
            IdVentas = idVentas, // Asignar el ID de la venta para que el frontend pueda identificar a qué venta pertenece
            IdCatTipoMetodoPago = metodoPagoCliente.IdCatTipoMetodoPago,
            InformacionMetodoPago = metodoPagoCliente.InformacionMetodoPago,
            Observaciones = metodoPagoCliente.Observaciones,
            Activo = metodoPagoCliente.Activo,
            FechaCreacion = metodoPagoCliente.FechaCreacion,
            TarjetaCredito = null, // Se deserializa en el cliente desde InformacionMetodoPago
            TransferenciaBancaria = null // Se deserializa en el cliente desde InformacionMetodoPago
        };
    }

    /// <summary>
    /// Construye el nombre completo a partir de nombres, apellidos o razón social
    /// </summary>
    private static string ConstruirNombreCompleto(EntidadesCliente.Interviniente interviniente)
    {
        if (!string.IsNullOrWhiteSpace(interviniente.Nombres) ||
            !string.IsNullOrWhiteSpace(interviniente.Apellidos))
        {
            return $"{interviniente.Nombres} {interviniente.Apellidos}".Trim();
        }

        return interviniente.RazonSocial ?? string.Empty;
    }

    /// <summary>
    /// Parsea IdMetodosPago (JSON string) a List<Guid>?
    /// </summary>
    private static List<Guid>? ParsearIdMetodosPago(string? idMetodosPagoJson)
    {
        if (string.IsNullOrWhiteSpace(idMetodosPagoJson))
        {
            return null;
        }

        try
        {
            var ids = JsonSerializer.Deserialize<List<Guid>>(idMetodosPagoJson);
            return ids;
        }
        catch
        {
            // Si falla el parseo, retornar null
            return null;
        }
    }
}
