using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Interviniente = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Interviniente;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Obtiene la ficha de una venta (información producto, contratante y facturación) para el endpoint /info.
/// </summary>
public class ObtenerFichaVentaClienteCasoDeUso : IObtenerFichaVentaClienteCasoDeUso
{
    private const string EstadoActivo = "Activo";
    private const string EstadoInactivo = "Inactivo";
    private const string MonedaDefault = "USD";
    /// <summary>Sponsor por defecto para consultar nombres de grupo/producto/plan en catálogo cuando no se recibe en el request.</summary>
    private const long DefaultSponsorIdParaCatalogos = 9L;

    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IDocumentoRepositorio _documentoRepositorio;
    private readonly IObtencionMetodosPagoServicio _obtencionMetodosPagoServicio;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly IServicioCompania _servicioCompania;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="ObtenerFichaVentaClienteCasoDeUso"/>.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "S107:Methods should not have too many parameters", Justification = "Caso de uso con dependencias de repositorios y servicios; ILoggerPort para registro de JsonException en parseo de InformacionMetodoPago.")]
    public ObtenerFichaVentaClienteCasoDeUso(
        IVentaRepositorio ventaRepositorio,
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        IDocumentoRepositorio documentoRepositorio,
        IObtencionMetodosPagoServicio obtencionMetodosPagoServicio,
        IServicioCatalogos servicioCatalogos,
        IServicioUsuarios servicioUsuarios,
        IServicioCompania servicioCompania,
        ILoggerPort loggerEventGrid)
    {
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _documentoRepositorio = documentoRepositorio ?? throw new ArgumentNullException(nameof(documentoRepositorio));
        _obtencionMetodosPagoServicio = obtencionMetodosPagoServicio ?? throw new ArgumentNullException(nameof(obtencionMetodosPagoServicio));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _servicioCompania = servicioCompania ?? throw new ArgumentNullException(nameof(servicioCompania));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<(InformacionProductoDto? Producto, IInformacionContratanteDto? Contratante, IInformacionTitularDto? Titular, DatosFacturacionDto? Facturacion)> EjecutarAsync(
        Guid idCliente,
        Guid? idVenta,
        CancellationToken cancellationToken = default)
    {
        var venta = await ResolverVentaAsync(idCliente, idVenta, cancellationToken);
        if (venta == null)
        {
            return (null, null, null, null);
        }

        var producto = await ConstruirInformacionProductoAsync(venta, cancellationToken);
        var contratante = await ConstruirInformacionContratanteAsync(venta, cancellationToken);
        var titular = await ConstruirInformacionTitularAsync(venta, contratante, cancellationToken);
        var facturacion = await ConstruirDatosFacturacionAsync(venta, cancellationToken);

        return (producto, contratante, titular, facturacion);
    }

    /// <summary>Código del catálogo estado de venta (ESTADO) para resolver COMPLETADO a código y GUID.</summary>
    private const string CodigoCatalogoEstadoVenta = "ESTADO";

    /// <summary>Código del catálogo maestro PERIODICIDADES (misma clave que en ventas / front) para etiqueta de periodicidad de pago.</summary>
    private const string CodigoCatalogoPeriodicidades = "PERIODICIDADES";

    private async Task<Venta?> ResolverVentaAsync(Guid idCliente, Guid? idVenta, CancellationToken cancellationToken)
    {
        if (idVenta.HasValue && idVenta.Value != Guid.Empty)
        {
            var v = await _ventaRepositorio.ObtenerPorIdAsync(idVenta.Value, cancellationToken);
            if (v != null && (v.IdClienteTipoContratante == idCliente || v.IdClienteTipoTitular == idCliente))
            {
                return v;
            }
        }

        var idsCompletado = await _servicioCatalogos.ObtenerValoresEstadoParaFiltroAsync(
            CodigoCatalogoEstadoVenta,
            new[] { VentaConsultaHelper.CodigoEstadoCompletado },
            cancellationToken);
        var usarIdsCatEstado = idsCompletado != null && idsCompletado.Count > 0;
        var filtros = usarIdsCatEstado
            ? new ConsultarVentasFiltros(IdCliente: idCliente, IdsCatEstado: idsCompletado, SoloVentasActivas: false)
            : new ConsultarVentasFiltros(IdCliente: idCliente, IdCatEstado: VentaConsultaHelper.CodigoEstadoCompletado, SoloVentasActivas: false);
        var ventas = await _ventaRepositorio.ConsultarTodosAsync(filtros, cancellationToken);
        return ventas.OrderByDescending(v => v.FechaVenta ?? v.FechaCreacion).FirstOrDefault();
    }

    private async Task<InformacionProductoDto?> ConstruirInformacionProductoAsync(Venta venta, CancellationToken cancellationToken)
    {
        var documentos = await _documentoRepositorio.ObtenerPorIdVentasAsync(venta.IdVentas, cancellationToken);
        var docConCertificado = documentos.FirstOrDefault(d => !string.IsNullOrWhiteSpace(d.NumeroCertificado));
        var doc = docConCertificado ?? documentos.FirstOrDefault();

        var fechaCreacion = venta.FechaCreacion;
        var fechaVenta = venta.FechaVenta ?? fechaCreacion;
        var fechaVence = venta.CoberturaHasta;
        var venceFormateado = fechaVence.HasValue ? FormatearFecha(fechaVence.Value) : string.Empty;

        var (nombreVendedor, idLugar, nombreLugar) = await ObtenerDatosVendedorAsync(venta, cancellationToken);
        var (_, _, _, coverages, assistanceServices) = await ObtenerNombresYEnlacesPlanAsync(venta, cancellationToken);
        var periodoContratoTexto = await ResolverTextoPeriodoContratoParaFichaAsync(venta, cancellationToken).ConfigureAwait(false);

        var ventaDto = new InformacionVentaDto
        {
            IdVenta = venta.IdVentas,
            Poliza = string.IsNullOrWhiteSpace(venta.NumeroPoliza)
                ? string.Empty
                : venta.NumeroPoliza.Trim(),
            Estado = venta.Activo ? EstadoActivo : EstadoInactivo,
            Certificado = doc?.NumeroCertificado ?? string.Empty,
            FechaCreacion = FormatearFecha(fechaCreacion),
            FechaVenta = FormatearFecha(fechaVenta),
            FechaVence = venceFormateado,
            Vence = venceFormateado,
            Periodo = periodoContratoTexto,
            GraciaDias = venta.CoberturaMesGracia.HasValue ? $"{venta.CoberturaMesGracia} días" : string.Empty,
            Tarifa = venta.Monto.ToString("F2", CultureInfo.InvariantCulture),
            Moneda = MonedaDefault,
            Coverages = coverages,
            AssistanceServices = assistanceServices
        };

        var vendedorDto = new InformacionVendedorDto
        {
            IdVendedor = venta.IdVendedor,
            NombreVendedor = nombreVendedor,
            IdLugar = idLugar,
            NombreLugar = nombreLugar
        };

        var documentacionDto = new InformacionDocumentacionDto
        {
            SinDocumentacion = documentos.Count == 0
        };

        return new InformacionProductoDto
        {
            Venta = ventaDto,
            Vendedor = vendedorDto,
            Documentacion = documentacionDto
        };
    }

    /// <summary>
    /// Texto para el campo Período de la ficha: prioriza <see cref="Venta.IdCatPeriodicidadPago"/> resuelto contra catálogo PERIODICIDADES;
    /// si no hay descripción (catálogo vacío o error), devuelve el valor almacenado; si no hay periodicidad, usa <see cref="Venta.IdCatPeriodo"/> con la misma lógica.
    /// </summary>
    private async Task<string> ResolverTextoPeriodoContratoParaFichaAsync(Venta venta, CancellationToken cancellationToken)
    {
        var desdePeriodicidad = await ResolverTextoDesdeIdCatalogoPeriodicidadesAsync(
            venta.IdCatPeriodicidadPago,
            cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(desdePeriodicidad))
        {
            return desdePeriodicidad;
        }

        return await ResolverTextoDesdeIdCatalogoPeriodicidadesAsync(
            venta.IdCatPeriodo,
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Resuelve la descripción en catálogo PERIODICIDADES por GUID o código; ante fallo del servicio registra y devuelve el literal de BD si existe.
    /// </summary>
    private async Task<string> ResolverTextoDesdeIdCatalogoPeriodicidadesAsync(string? idCatalogoDetalleOCodigo, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idCatalogoDetalleOCodigo))
        {
            return string.Empty;
        }

        var raw = idCatalogoDetalleOCodigo.Trim();
        try
        {
            var catalogo = await _servicioCatalogos
                .ObtenerCatalogoCompletoAsync(CodigoCatalogoPeriodicidades, cancellationToken)
                .ConfigureAwait(false);
            var descripcion = InfoClienteCatalogosHelper.ResolverDescripcionDesdeCatalogo(catalogo, raw);
            if (!string.IsNullOrWhiteSpace(descripcion))
            {
                return descripcion.Trim();
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al resolver periodicidad de pago desde catálogo PERIODICIDADES; se usa valor almacenado en venta si existe.",
                ex,
                new Dictionary<string, string> { { "IdReferencia", raw } });
        }

        return raw;
    }

    /// <summary>
    /// Obtiene los nombres de grupo de producto, producto y plan, y las URLs de coberturas y asistencia desde el catálogo de planes (gRPC).
    /// Ante fallo o plan no encontrado retorna cadenas vacías o null para no afectar el resto de la ficha.
    /// </summary>
    private async Task<(string GrupoProducto, string Producto, string Plan, string? Coverages, string? AssistanceServices)> ObtenerNombresYEnlacesPlanAsync(Venta venta, CancellationToken cancellationToken)
    {
        if (venta.IdPlan <= 0)
        {
            return (string.Empty, string.Empty, string.Empty, null, null);
        }

        try
        {
            var planes = await _servicioCatalogos.ObtenerPlanesCompletosAsync(DefaultSponsorIdParaCatalogos, cancellationToken);
            if (planes != null && planes.TryGetValue(venta.IdPlan, out var info))
            {
                return (
                    info.GrupoProductoNombre ?? string.Empty,
                    info.ProductoNombre ?? string.Empty,
                    info.PlanNombre ?? string.Empty,
                    info.Coverages,
                    info.AssistanceServices
                );
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener nombres y enlaces del plan desde catálogo; se retornan valores vacíos para no fallar la ficha.", ex, new Dictionary<string, string> { { "IdPlan", venta.IdPlan.ToString() } });
        }

        return (string.Empty, string.Empty, string.Empty, null, null);
    }

    /// <summary>
    /// Obtiene el nombre del vendedor desde la tabla Usuarios (por IdVendedor) y el IdLugar/nombre del lugar desde la venta y tabla Lugares:
    /// IdLugar = Venta.IdLugar; nombre del lugar se consulta vía servicio de usuarios (tabla Lugares). Si no existen en las tablas se devuelven vacíos.
    /// </summary>
    private async Task<(string NombreVendedor, Guid IdLugar, string NombreLugar)> ObtenerDatosVendedorAsync(Venta venta, CancellationToken cancellationToken)
    {
        var nombreVendedor = string.Empty;
        var idLugar = venta.IdLugar;
        var nombreLugar = string.Empty;
        var idCompania = (Guid?)venta.IdCompania;

        // Nombre del vendedor: tabla Usuarios por IdVendedor
        if (venta.IdVendedor != Guid.Empty)
        {
            try
            {
                var usuariosDict = await _servicioUsuarios.ObtenerInformacionUsuariosAsync(
                    new[] { venta.IdVendedor },
                    idCompania,
                    cancellationToken).ConfigureAwait(false);
                if (usuariosDict.TryGetValue(venta.IdVendedor, out var info))
                {
                    nombreVendedor = info.NombreCompleto ?? string.Empty;
                }
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error("Error al obtener nombre del vendedor desde servicio de usuarios; se retorna vacío para no fallar la ficha.", ex, new Dictionary<string, string> { { "IdVendedor", venta.IdVendedor.ToString() } });
            }
        }

        // Nombre del lugar: tabla Lugares por Venta.IdLugar (vía servicio de usuarios)
        if (venta.IdLugar != Guid.Empty)
        {
            try
            {
                var nombre = await _servicioUsuarios.ObtenerNombreLugarAsync(
                    venta.IdLugar,
                    idCompania,
                    cancellationToken).ConfigureAwait(false);
                nombreLugar = nombre ?? string.Empty;
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error("Error al obtener nombre del lugar desde servicio de usuarios (Lugares); se retorna vacío para no fallar la ficha.", ex, new Dictionary<string, string> { { "IdLugar", venta.IdLugar.ToString() } });
            }
        }

        return (nombreVendedor, idLugar, nombreLugar);
    }

    /// <summary>
    /// Elige el método de pago del cliente indicado si existe en la lista unificada; si no, el primero disponible.
    /// </summary>
    private static MetodoPagoCliente? SeleccionarMetodoPagoPreferido(
        IReadOnlyList<MetodoPagoCliente> metodosPago,
        Guid idClientePreferido)
    {
        if (metodosPago.Count == 0)
        {
            return null;
        }

        if (idClientePreferido != Guid.Empty)
        {
            var delCliente = metodosPago.FirstOrDefault(m => m.IdClientes == idClientePreferido);
            if (delCliente != null)
            {
                return delCliente;
            }
        }

        return metodosPago.FirstOrDefault();
    }

    /// <summary>
    /// Construye los datos de presentación de método de pago para la ficha (enmascarado, banco, tipo, flags).
    /// </summary>
    private async Task<(string NumeroEnmascarado, string NombreBanco, string TipoCuentaTexto, bool EsTarjeta, bool EsNumeroCuenta)>
        ConstruirPresentacionMetodoPagoParaFichaAsync(
            Venta venta,
            MetodoPagoCliente? metodo,
            CancellationToken cancellationToken)
    {
        if (metodo == null)
        {
            return (string.Empty, string.Empty, string.Empty, false, false);
        }

        var extraccion = await _obtencionMetodosPagoServicio.ExtraerDatosMetodoPagoAsync(metodo, cancellationToken).ConfigureAwait(false);
        var idTipoPagoLeido = extraccion.idTipoPago;
        var tipoDesdeServicio = extraccion.tipoCuenta;
        var numeroCuenta = extraccion.numeroCuenta;

        var (nombreBanco, tipoCuentaDesdeJson) = ExtraerBancoYTipoCuenta(metodo);
        var idTipoEfectivo = ResolverIdTipoPagoEfectivo(metodo, idTipoPagoLeido);
        var tipoCuentaTexto = await ResolverTextoTipoPagoParaFichaAsync(
            metodo,
            idTipoEfectivo,
            tipoDesdeServicio,
            tipoCuentaDesdeJson,
            cancellationToken).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(nombreBanco) && venta.IdCompania != Guid.Empty)
        {
            var resultadoCompania = await _servicioCompania
                .ObtenerNombreCompaniaAsync(venta.IdCompania, cancellationToken)
                .ConfigureAwait(false);
            if (resultadoCompania.EsExitoso && !string.IsNullOrWhiteSpace(resultadoCompania.Valor))
            {
                nombreBanco = resultadoCompania.Valor;
            }
        }

        var ultimos4Payload = ExtraerUltimos4DigitosDesdeMetodoPago(metodo);
        var numeroEnmascarado = EnmascararNumeroCuenta(numeroCuenta, ultimos4Payload);

        var esTarjeta = idTipoEfectivo == 1;
        var esNumeroCuenta = idTipoEfectivo == 2;

        return (numeroEnmascarado, nombreBanco ?? string.Empty, tipoCuentaTexto ?? string.Empty, esTarjeta, esNumeroCuenta);
    }

    private async Task<IInformacionContratanteDto?> ConstruirInformacionContratanteAsync(Venta venta, CancellationToken cancellationToken)
    {
        if (venta.IdClienteTipoContratante == Guid.Empty)
        {
            return null;
        }

        var cliente = await _clienteRepositorio.ObtenerPorIdAsync(venta.IdClienteTipoContratante, cancellationToken);
        if (cliente == null)
        {
            return null;
        }

        var interviniente = await _intervinienteRepositorio.ObtenerPorIdAsync(cliente.IdIntervinientes, cancellationToken);
        if (interviniente == null)
        {
            return null;
        }

        var metodosPago = await _obtencionMetodosPagoServicio.ObtenerMetodosPagoAsync(venta, cancellationToken);
        var metodoPreferidoContratante = SeleccionarMetodoPagoPreferido(metodosPago, venta.IdClienteTipoContratante);
        var (numeroEnmascarado, nombreBanco, tipoCuentaTexto, esTarjeta, esNumeroCuenta) =
            await ConstruirPresentacionMetodoPagoParaFichaAsync(venta, metodoPreferidoContratante, cancellationToken).ConfigureAwait(false);

        // Dirección completa desde tabla Interviniente: IdCatProvincia, IdCatCiudad y Direccion
        var (direccionCompleta, _, _) = await ConstruirDireccionCompletaDesdeIntervinienteAsync(interviniente, cancellationToken).ConfigureAwait(false);

        return new InformacionIntervinienteBaseDto
        {
            Identificacion = interviniente.NumeroIdentificacion ?? string.Empty,
            NumeroCuentaEnmascarado = numeroEnmascarado,
            NombresApellidos = ConstruirNombresCompletos(interviniente),
            Banco = nombreBanco ?? string.Empty,
            Direccion = direccionCompleta,
            IdCiudad = interviniente.IdCatCiudad ?? string.Empty,
            IdProvincia = interviniente.IdCatProvincia ?? string.Empty,
            Parroquia = null,
            IdGenero = cliente.IdCatGenero,
            IdEstadoCivil = cliente.IdCatEstadoCivil,
            TipoCuenta = tipoCuentaTexto,
            EsTarjeta = esTarjeta,
            EsNumeroCuenta = esNumeroCuenta,
            Email = interviniente.CorreoElectronico ?? string.Empty,
            FechaNacimiento = FormatearFechaNacimientoCliente(cliente.FechaNacimiento)
        };
    }

    /// <summary>
    /// Construye la información del titular de la venta (identificación, nombres, dirección; datos de pago si es el mismo que el contratante).
    /// </summary>
    /// <param name="contratanteConstruido">Contratante ya construido; se reutiliza para datos de pago cuando titular y contratante son la misma persona.</param>
    private async Task<IInformacionTitularDto?> ConstruirInformacionTitularAsync(Venta venta, IInformacionContratanteDto? contratanteConstruido, CancellationToken cancellationToken)
    {
        if (venta.IdClienteTipoTitular == Guid.Empty)
        {
            return null;
        }

        var cliente = await _clienteRepositorio.ObtenerPorIdAsync(venta.IdClienteTipoTitular, cancellationToken);
        if (cliente == null)
        {
            return null;
        }

        var interviniente = await _intervinienteRepositorio.ObtenerPorIdAsync(cliente.IdIntervinientes, cancellationToken);
        if (interviniente == null)
        {
            return null;
        }

        var (direccionCompleta, _, _) = await ConstruirDireccionCompletaDesdeIntervinienteAsync(interviniente, cancellationToken).ConfigureAwait(false);

        // Misma persona: reutilizar ficha del contratante. Distintos: preferir método del titular en la lista unificada (fallback al primero).
        var numeroEnmascarado = string.Empty;
        var nombreBanco = string.Empty;
        var tipoCuentaTexto = string.Empty;
        var esTarjeta = false;
        var esNumeroCuenta = false;
        if (venta.IdClienteTipoTitular == venta.IdClienteTipoContratante && contratanteConstruido != null)
        {
            numeroEnmascarado = contratanteConstruido.NumeroCuentaEnmascarado;
            nombreBanco = contratanteConstruido.Banco;
            tipoCuentaTexto = contratanteConstruido.TipoCuenta;
            esTarjeta = contratanteConstruido.EsTarjeta;
            esNumeroCuenta = contratanteConstruido.EsNumeroCuenta;
        }
        else if (venta.IdClienteTipoTitular != venta.IdClienteTipoContratante)
        {
            var metodosPago = await _obtencionMetodosPagoServicio.ObtenerMetodosPagoAsync(venta, cancellationToken).ConfigureAwait(false);
            var metodoTitular = SeleccionarMetodoPagoPreferido(metodosPago, venta.IdClienteTipoTitular);
            var presentacion = await ConstruirPresentacionMetodoPagoParaFichaAsync(venta, metodoTitular, cancellationToken).ConfigureAwait(false);
            numeroEnmascarado = presentacion.NumeroEnmascarado;
            nombreBanco = presentacion.NombreBanco;
            tipoCuentaTexto = presentacion.TipoCuentaTexto;
            esTarjeta = presentacion.EsTarjeta;
            esNumeroCuenta = presentacion.EsNumeroCuenta;
        }

        return new InformacionIntervinienteBaseDto
        {
            Identificacion = interviniente.NumeroIdentificacion ?? string.Empty,
            NumeroCuentaEnmascarado = numeroEnmascarado,
            NombresApellidos = ConstruirNombresCompletos(interviniente),
            Banco = nombreBanco,
            Direccion = direccionCompleta,
            IdCiudad = interviniente.IdCatCiudad ?? string.Empty,
            IdProvincia = interviniente.IdCatProvincia ?? string.Empty,
            Parroquia = null,
            IdGenero = cliente.IdCatGenero,
            IdEstadoCivil = cliente.IdCatEstadoCivil,
            TipoCuenta = tipoCuentaTexto,
            EsTarjeta = esTarjeta,
            EsNumeroCuenta = esNumeroCuenta,
            Email = interviniente.CorreoElectronico ?? string.Empty,
            FechaNacimiento = FormatearFechaNacimientoCliente(cliente.FechaNacimiento)
        };
    }

    /// <summary>
    /// Formatea la fecha de nacimiento del cliente para la ficha (mismo criterio que datos generales: dd/MM/yyyy).
    /// </summary>
    private static string FormatearFechaNacimientoCliente(DateTime? fechaNacimiento) =>
        fechaNacimiento.HasValue
            ? fechaNacimiento.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
            : string.Empty;

    private async Task<DatosFacturacionDto?> ConstruirDatosFacturacionAsync(Venta venta, CancellationToken cancellationToken)
    {
        if (venta.IdIntervinienteTipoFacturacion == Guid.Empty)
        {
            return null;
        }

        var interviniente = await _intervinienteRepositorio.ObtenerPorIdAsync(venta.IdIntervinienteTipoFacturacion, cancellationToken);
        if (interviniente == null)
        {
            return null;
        }

        // Priorizar celular; si está vacío, usar teléfono de casa para enviar a Affinity/ficha
        var telefono = !string.IsNullOrWhiteSpace(interviniente.Celular)
            ? interviniente.Celular
            : interviniente.Telefono ?? string.Empty;

        // Dirección completa desde tabla Interviniente: IdCatProvincia, IdCatCiudad y Direccion
        var (direccionCompleta, _, _) = await ConstruirDireccionCompletaDesdeIntervinienteAsync(interviniente, cancellationToken);

        return new DatosFacturacionDto
        {
            Identificacion = interviniente.NumeroIdentificacion ?? string.Empty,
            Telefono = telefono,
            NombresApellidos = ConstruirNombresCompletos(interviniente),
            Email = interviniente.CorreoElectronico ?? string.Empty,
            Direccion = direccionCompleta
        };
    }

    /// <summary>
    /// Construye la dirección completa de un interviniente usando provincia, ciudad y dirección de la tabla Intervinientes (contratante o facturador).
    /// Devuelve además los nombres de provincia y ciudad para uso en formularios.
    /// </summary>
    private async Task<(string Direccion, string? Provincia, string? Ciudad)> ConstruirDireccionCompletaDesdeIntervinienteAsync(Interviniente interviniente, CancellationToken cancellationToken)
    {
        var direccionTexto = (interviniente.Direccion ?? string.Empty).Trim();
        var tieneProvincia = !string.IsNullOrWhiteSpace(interviniente.IdCatProvincia);
        var tieneCiudad = !string.IsNullOrWhiteSpace(interviniente.IdCatCiudad);

        if (!tieneProvincia && !tieneCiudad)
        {
            return (direccionTexto, null, null);
        }

        var (nombreProvincia, nombreCiudad) = await ResolverNombresProvinciaYCiudadAsync(interviniente, tieneProvincia, tieneCiudad, cancellationToken).ConfigureAwait(false);
        var partes = ConstruirPartesDireccion(nombreProvincia, nombreCiudad, direccionTexto);
        var direccionCompleta = partes.Count > 0 ? string.Join(", ", partes) : direccionTexto;
        return (direccionCompleta, nombreProvincia, nombreCiudad);
    }

    /// <summary>
    /// Resuelve los nombres de provincia y ciudad desde el catálogo según los IDs del interviniente.
    /// </summary>
    private async Task<(string? NombreProvincia, string? NombreCiudad)> ResolverNombresProvinciaYCiudadAsync(
        Interviniente interviniente,
        bool tieneProvincia,
        bool tieneCiudad,
        CancellationToken cancellationToken)
    {
        var tProvincias = tieneProvincia ? _servicioCatalogos.ObtenerCatalogoCompletoAsync("provincias", cancellationToken) : Task.FromResult<CatalogoCompleto?>(null);
        var tCiudades = tieneCiudad ? _servicioCatalogos.ObtenerCatalogoCompletoAsync("ciudades", cancellationToken) : Task.FromResult<CatalogoCompleto?>(null);
        await Task.WhenAll(tProvincias, tCiudades).ConfigureAwait(false);

        var catProvincias = await tProvincias.ConfigureAwait(false);
        var catCiudades = await tCiudades.ConfigureAwait(false);
        var nombreProvincia = tieneProvincia ? InfoClienteCatalogosHelper.ResolverDescripcionDesdeCatalogo(catProvincias, interviniente.IdCatProvincia) : null;
        var nombreCiudad = tieneCiudad ? InfoClienteCatalogosHelper.ResolverDescripcionDesdeCatalogo(catCiudades, interviniente.IdCatCiudad) : null;
        return (nombreProvincia, nombreCiudad);
    }

    /// <summary>
    /// Resuelve la descripción del estado civil: primero desde catálogo (estadosCiviles/EstadoCivil);
    /// si no se encuentra, por IdCatalogoDetalles con ObtenerDetalleCatalogoPorIdAsync.
    /// </summary>
    private async Task<string?> ResolverEstadoCivilAsync(string? idCatEstadoCivil, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idCatEstadoCivil))
        {
            return null;
        }

        var catalogo = await _servicioCatalogos.ObtenerCatalogoCompletoAsync("estadosCiviles", cancellationToken).ConfigureAwait(false);
        var descripcion = InfoClienteCatalogosHelper.ResolverDescripcionDesdeCatalogo(catalogo, idCatEstadoCivil);
        if (!string.IsNullOrWhiteSpace(descripcion))
        {
            return descripcion;
        }

        catalogo = await _servicioCatalogos.ObtenerCatalogoCompletoAsync("EstadoCivil", cancellationToken).ConfigureAwait(false);
        descripcion = InfoClienteCatalogosHelper.ResolverDescripcionDesdeCatalogo(catalogo, idCatEstadoCivil);
        if (!string.IsNullOrWhiteSpace(descripcion))
        {
            return descripcion;
        }

        if (Guid.TryParse(idCatEstadoCivil, out var guidEstadoCivil))
        {
            var detalle = await _servicioCatalogos.ObtenerDetalleCatalogoPorIdAsync(guidEstadoCivil, cancellationToken).ConfigureAwait(false);
            if (detalle.HasValue && !string.IsNullOrWhiteSpace(detalle.Value.Valor))
            {
                return detalle.Value.Valor;
            }
        }

        return null;
    }

    /// <summary>
    /// Arma la lista de partes de la dirección (provincia, ciudad, texto) omitiendo valores vacíos.
    /// </summary>
    private static List<string> ConstruirPartesDireccion(string? nombreProvincia, string? nombreCiudad, string direccionTexto)
    {
        var partes = new List<string>(3);
        if (!string.IsNullOrWhiteSpace(nombreProvincia))
            partes.Add(nombreProvincia!);
        if (!string.IsNullOrWhiteSpace(nombreCiudad))
            partes.Add(nombreCiudad!);
        if (!string.IsNullOrWhiteSpace(direccionTexto))
            partes.Add(direccionTexto);
        return partes;
    }

    private static string FormatearFecha(DateTime? fecha)
    {
        if (!fecha.HasValue || fecha.Value == default)
        {
            return string.Empty;
        }

        return fecha.Value.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Construye el nombre completo del interviniente.
    /// Cuando es empresa (RazonSocial con valor), siempre usa la razón social y no el nombre/apellido.
    /// </summary>
    private static string ConstruirNombresCompletos(Interviniente i)
    {
        if (!string.IsNullOrWhiteSpace(i.RazonSocial))
        {
            return i.RazonSocial.Trim();
        }

        if (!string.IsNullOrWhiteSpace(i.Nombres) || !string.IsNullOrWhiteSpace(i.Apellidos))
        {
            return $"{i.Nombres} {i.Apellidos}".Trim();
        }

        return string.Empty;
    }

    /// <summary>
    /// Determina si el método es tarjeta (1), cuenta/transferencia (2) u otro, priorizando el payload JSON
    /// sobre <c>idTipoPago</c> por defecto (1) cuando el JSON no traía el campo.
    /// </summary>
    private long ResolverIdTipoPagoEfectivo(MetodoPagoCliente? metodo, long idTipoPagoLeido)
    {
        if (metodo == null || string.IsNullOrWhiteSpace(metodo.InformacionMetodoPago))
        {
            return idTipoPagoLeido;
        }

        try
        {
            using var doc = JsonDocument.Parse(metodo.InformacionMetodoPago);
            var root = doc.RootElement;
            var p = root.TryGetProperty("payload", out var payload) && payload.ValueKind == JsonValueKind.Object
                ? payload
                : root;
            var idDesdeJson = ResolverIdTipoPagoDesdePayloadJson(p);
            if (idDesdeJson.HasValue)
            {
                return idDesdeJson.Value;
            }
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error(
                "JSON inválido en InformacionMetodoPago al resolver tipo de pago; se usa catálogo o id leído.",
                ex);
        }

        return ResolverIdTipoPagoDesdeCatalogoMetodo(metodo.IdCatTipoMetodoPago, idTipoPagoLeido);
    }

    /// <summary>
    /// Resuelve 1 (tarjeta) o 2 (cuenta) desde el JSON del método de pago; null si no hay señal clara.
    /// </summary>
    private static long? ResolverIdTipoPagoDesdePayloadJson(JsonElement p)
    {
        var tieneTarjeta = p.TryGetProperty("NumeroTarjeta", out var nt)
            && nt.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(nt.GetString());
        var tieneCuenta = p.TryGetProperty("NumeroCuenta", out var nc)
            && nc.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(nc.GetString());
        if (tieneTarjeta && !tieneCuenta)
        {
            return 1;
        }

        if (tieneCuenta && !tieneTarjeta)
        {
            return 2;
        }

        if (tieneTarjeta)
        {
            return 1;
        }

        return tieneCuenta ? 2 : null;
    }

    /// <summary>
    /// Resuelve el id de tipo de pago efectivo usando el código de catálogo del método.
    /// </summary>
    private static long ResolverIdTipoPagoDesdeCatalogoMetodo(string? idCatTipoMetodoPago, long idTipoPagoLeido)
    {
        var cat = idCatTipoMetodoPago ?? string.Empty;
        if (cat.Contains("TARJETA", StringComparison.OrdinalIgnoreCase))
        {
            return 1;
        }

        if (cat.Contains("TRANSFER", StringComparison.OrdinalIgnoreCase)
            || cat.Contains("BANCARIA", StringComparison.OrdinalIgnoreCase)
            || cat.Contains("DEBITO", StringComparison.OrdinalIgnoreCase))
        {
            return 2;
        }

        return idTipoPagoLeido;
    }

    /// <summary>
    /// Texto para <see cref="IInformacionContratanteDto.TipoCuenta"/>: marca de tarjeta o tipo de cuenta; vacío si no hay dato (la UI muestra el texto por defecto).
    /// </summary>
    private async Task<string> ResolverTextoTipoPagoParaFichaAsync(
        MetodoPagoCliente? metodo,
        long idTipoEfectivo,
        string? tipoDesdeServicio,
        string? tipoCuentaNombreBancoJson,
        CancellationToken cancellationToken)
    {
        if (metodo == null)
        {
            return string.Empty;
        }

        if (idTipoEfectivo == 1)
        {
            return NormalizarTextoTipoPagoTarjetaFicha(tipoDesdeServicio, tipoCuentaNombreBancoJson);
        }

        if (idTipoEfectivo == 2)
        {
            return await ResolverTextoTipoPagoCuentaParaFichaAsync(
                tipoCuentaNombreBancoJson,
                tipoDesdeServicio,
                cancellationToken).ConfigureAwait(false);
        }

        return string.Empty;
    }

    /// <summary>
    /// Texto de tipo para tarjeta en ficha: prioriza servicio y cae al JSON.
    /// </summary>
    private static string NormalizarTextoTipoPagoTarjetaFicha(string? tipoDesdeServicio, string? tipoCuentaNombreBancoJson)
    {
        var t = !string.IsNullOrWhiteSpace(tipoDesdeServicio)
            ? tipoDesdeServicio
            : tipoCuentaNombreBancoJson;
        return string.IsNullOrWhiteSpace(t) ? string.Empty : t.Trim();
    }

    /// <summary>
    /// Texto de tipo para cuenta/transferencia: resuelve descripción por id o devuelve el literal.
    /// </summary>
    private async Task<string> ResolverTextoTipoPagoCuentaParaFichaAsync(
        string? tipoCuentaNombreBancoJson,
        string? tipoDesdeServicio,
        CancellationToken cancellationToken)
    {
        var raw = !string.IsNullOrWhiteSpace(tipoCuentaNombreBancoJson)
            ? tipoCuentaNombreBancoJson
            : tipoDesdeServicio;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var valor = raw.Trim();
        if (!long.TryParse(valor, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
        {
            return valor;
        }

        var desc = await _obtencionMetodosPagoServicio
            .ResolverDescripcionTipoCuentaAsync(valor, cancellationToken)
            .ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(desc) || string.Equals(desc.Trim(), valor, StringComparison.Ordinal))
        {
            return string.Empty;
        }

        return desc;
    }

    /// <summary>
    /// Obtiene los últimos 4 dígitos almacenados en el JSON del método de pago (sin desencriptar).
    /// </summary>
    private string? ExtraerUltimos4DigitosDesdeMetodoPago(MetodoPagoCliente? metodoPago)
    {
        if (metodoPago == null || string.IsNullOrWhiteSpace(metodoPago.InformacionMetodoPago))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(metodoPago.InformacionMetodoPago);
            var root = doc.RootElement;
            var p = root.TryGetProperty("payload", out var payload) && payload.ValueKind == JsonValueKind.Object
                ? payload
                : root;
            if (p.TryGetProperty("Ultimos4Digitos", out var u4) && u4.ValueKind == JsonValueKind.String)
            {
                return u4.GetString();
            }
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error(
                "JSON inválido en InformacionMetodoPago al extraer últimos 4 dígitos; se retorna null.",
                ex);
            return null;
        }

        return null;
    }

    private (string? NombreBanco, string? TipoCuenta) ExtraerBancoYTipoCuenta(MetodoPagoCliente? metodoPago)
    {
        if (metodoPago == null || string.IsNullOrWhiteSpace(metodoPago.InformacionMetodoPago))
        {
            return (null, null);
        }

        try
        {
            using var doc = JsonDocument.Parse(metodoPago.InformacionMetodoPago);
            var root = doc.RootElement;
            var elementToRead = root.TryGetProperty("payload", out var payload) ? payload : root;
            var nombreBanco = elementToRead.TryGetProperty("NombreBanco", out var nb) ? nb.GetString() : null;
            var tipoCuenta = elementToRead.TryGetProperty("TipoCuenta", out var tc) ? tc.GetString() : null;
            return (nombreBanco, tipoCuenta);
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error("JSON inválido en InformacionMetodoPago al extraer banco y tipo de cuenta; se retorna null para valores por defecto en UI.", ex);
            return (null, null);
        }
    }

    private static string EnmascararNumeroCuenta(string? numeroCuenta, string? ultimos4DigitosPayload)
    {
        if (!string.IsNullOrWhiteSpace(numeroCuenta))
        {
            var limpio = new string(numeroCuenta.Where(char.IsDigit).ToArray());
            if (limpio.Length >= 4)
            {
                var ultimos4 = limpio.Substring(limpio.Length - 4);
                return $"XXXX XXXX XX{ultimos4}";
            }
        }

        if (!string.IsNullOrWhiteSpace(ultimos4DigitosPayload))
        {
            var soloDigitos = new string(ultimos4DigitosPayload.Where(char.IsDigit).ToArray());
            if (soloDigitos.Length >= 4)
            {
                var u4 = soloDigitos.Substring(soloDigitos.Length - 4);
                return $"XXXX XXXX XX{u4}";
            }
        }

        return string.Empty;
    }
}
