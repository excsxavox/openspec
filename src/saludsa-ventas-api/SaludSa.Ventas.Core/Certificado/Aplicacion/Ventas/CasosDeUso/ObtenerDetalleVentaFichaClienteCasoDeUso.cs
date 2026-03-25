using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Obtiene el detalle de una venta en formato estructurado para el panel "Ver Detalles".
/// Reutiliza ObtenerFichaVentaCliente y añade productoEspecificaciones y bienAsegurado cuando aplica.
/// </summary>
public class ObtenerDetalleVentaFichaClienteCasoDeUso : IObtenerDetalleVentaFichaClienteCasoDeUso
{
    private const string CodigoCatalogoEstadoVenta = "ESTADO";
    private const string CodigoCatalogoTipoContacto = "TIPO_CONTACTO";
    private const string CodigoVariableTipoContactoRepresentanteLegal = "REPRESENTANTE_LEGAL";
    private const string FragmentoTextoTipoContactoRepresentante = "REPRESENTANTE";
    /// <summary>Sponsor por defecto para consultar nombres de producto/plan en catálogo (ProductoEspecificaciones).</summary>
    private const long DefaultSponsorIdParaCatalogos = 9L;

    private readonly IObtenerFichaVentaClienteCasoDeUso _obtenerFichaVentaCliente;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IInmuebleRepositorio _inmuebleRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IContactoRepositorio _contactoRepositorio;
    private readonly IObtencionDatosAgenciaAsesorServicio _obtencionDatosAgenciaAsesor;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="ObtenerDetalleVentaFichaClienteCasoDeUso"/>.
    /// </summary>
    /// <param name="obtenerFichaVentaCliente">Caso de uso base de ficha de venta.</param>
    /// <param name="repositorios">Repositorios de venta, inmueble y cliente agrupados.</param>
    /// <param name="obtencionDatosAgenciaAsesor">Servicio de datos de agencia/asesor para inmueble.</param>
    /// <param name="servicioCatalogos">Servicio de catálogos.</param>
    /// <param name="loggerEventGrid">Puerto de logging para errores al formatear datos de ficha.</param>
    public ObtenerDetalleVentaFichaClienteCasoDeUso(
        IObtenerFichaVentaClienteCasoDeUso obtenerFichaVentaCliente,
        RepositoriosDetalleVentaFichaCliente repositorios,
        IObtencionDatosAgenciaAsesorServicio obtencionDatosAgenciaAsesor,
        IServicioCatalogos servicioCatalogos,
        ILoggerPort loggerEventGrid)
    {
        _obtenerFichaVentaCliente = obtenerFichaVentaCliente ?? throw new ArgumentNullException(nameof(obtenerFichaVentaCliente));
        ArgumentNullException.ThrowIfNull(repositorios);
        _ventaRepositorio = repositorios.VentaRepositorio ?? throw new ArgumentNullException(
            nameof(repositorios),
            $"{nameof(RepositoriosDetalleVentaFichaCliente.VentaRepositorio)} no puede ser null.");
        _inmuebleRepositorio = repositorios.InmuebleRepositorio ?? throw new ArgumentNullException(
            nameof(repositorios),
            $"{nameof(RepositoriosDetalleVentaFichaCliente.InmuebleRepositorio)} no puede ser null.");
        _clienteRepositorio = repositorios.ClienteRepositorio ?? throw new ArgumentNullException(
            nameof(repositorios),
            $"{nameof(RepositoriosDetalleVentaFichaCliente.ClienteRepositorio)} no puede ser null.");
        _intervinienteRepositorio = repositorios.IntervinienteRepositorio ?? throw new ArgumentNullException(
            nameof(repositorios),
            $"{nameof(RepositoriosDetalleVentaFichaCliente.IntervinienteRepositorio)} no puede ser null.");
        _contactoRepositorio = repositorios.ContactoRepositorio ?? throw new ArgumentNullException(
            nameof(repositorios),
            $"{nameof(RepositoriosDetalleVentaFichaCliente.ContactoRepositorio)} no puede ser null.");
        _obtencionDatosAgenciaAsesor = obtencionDatosAgenciaAsesor ?? throw new ArgumentNullException(nameof(obtencionDatosAgenciaAsesor));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<DetalleVentaFichaClienteResponse> EjecutarAsync(
        Guid idCliente,
        Guid? idVenta,
        CancellationToken cancellationToken = default)
    {
        var (producto, contratante, _, facturacion) = await _obtenerFichaVentaCliente.EjecutarAsync(idCliente, idVenta, cancellationToken);

        var venta = await ResolverVentaAsync(idCliente, idVenta, cancellationToken);

        CoberturasBeneficiosDto? coberturasBeneficios = null;
        if (producto != null && (producto.Venta.Coverages != null || producto.Venta.AssistanceServices != null))
        {
            coberturasBeneficios = new CoberturasBeneficiosDto
            {
                Coverages = producto.Venta.Coverages,
                AssistanceServices = producto.Venta.AssistanceServices
            };
        }

        ProductoEspecificacionesDto? productoEspecificaciones = null;
        BienAseguradoDto? bienAsegurado = null;

        if (venta != null)
        {
            productoEspecificaciones = await ConstruirProductoEspecificacionesAsync(venta, producto, cancellationToken);
            bienAsegurado = await ConstruirBienAseguradoAsync(venta, cancellationToken);
        }
        else if (producto != null)
        {
            productoEspecificaciones = new ProductoEspecificacionesDto
            {
                Producto = string.Empty,
                Plan = string.Empty,
                ValorAnual = TarifaValorAnualFichaHelper.CalcularValorAnualParaFicha(
                    producto.Venta.Tarifa,
                    producto.Venta.Periodo,
                    _loggerEventGrid)
            };
        }

        return new DetalleVentaFichaClienteResponse
        {
            Producto = producto,
            Contratante = contratante,
            Facturacion = facturacion,
            CoberturasBeneficios = coberturasBeneficios,
            ProductoEspecificaciones = productoEspecificaciones,
            BienAsegurado = bienAsegurado
        };
    }

    /// <summary>
    /// Resuelve la venta a usar: por id si se proporciona y pertenece al cliente, o la más reciente completada del cliente.
    /// </summary>
    /// <param name="idCliente">Identificador del cliente.</param>
    /// <param name="idVenta">Identificador opcional de la venta.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>La venta encontrada o null si no hay ninguna.</returns>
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

    /// <summary>
    /// Construye el DTO de especificaciones del producto (nombre producto/plan, tipo estructura, giro, representante legal, bienes asegurados).
    /// </summary>
    /// <param name="venta">Venta de la que se obtienen los datos.</param>
    /// <param name="producto">Información de producto ya resuelta, o null.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Especificaciones del producto o null.</returns>
    private async Task<ProductoEspecificacionesDto?> ConstruirProductoEspecificacionesAsync(
        Venta venta,
        InformacionProductoDto? producto,
        CancellationToken cancellationToken)
    {
        var (_, _, tipoEstructura) = await _obtencionDatosAgenciaAsesor.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, cancellationToken);

        string? giroNegocio = null;
        Interviniente? intervinienteContratante = null;
        if (venta.IdClienteTipoContratante != Guid.Empty)
        {
            var clienteContratante = await _clienteRepositorio.ObtenerPorIdAsync(venta.IdClienteTipoContratante, cancellationToken);
            if (clienteContratante != null)
            {
                intervinienteContratante = await _intervinienteRepositorio.ObtenerPorIdAsync(
                    clienteContratante.IdIntervinientes,
                    cancellationToken);
                if (intervinienteContratante != null)
                {
                    giroNegocio = intervinienteContratante.GiroNegocio;
                }
            }
        }

        var representanteLegal = await ResolverRepresentanteLegalParaVentaAsync(
            venta,
            intervinienteContratante,
            cancellationToken);

        string? bienesAsegurados = null;
        var inmueble = await _inmuebleRepositorio.ObtenerPorIdVentasAsync(venta.IdVentas, cancellationToken);
        if (inmueble != null)
        {
            var intervinienteTitular = await ObtenerIntervinienteTitularAsync(venta, cancellationToken);
            if (intervinienteTitular != null)
            {
                var (tieneCoberturaEstructura, _, _) = DatosBienesAffinityHelper.DeterminarCoberturasYBienes(inmueble, intervinienteTitular);
                bienesAsegurados = tieneCoberturaEstructura ? "ESTRUCTURA Y CONTENIDO" : "SOLO CONTENIDO";
            }
            else
            {
                bienesAsegurados = "SOLO CONTENIDO";
            }
        }

        var (nombreProducto, nombrePlan) = await ObtenerNombresProductoYPlanAsync(venta, cancellationToken);
        return new ProductoEspecificacionesDto
        {
            Producto = nombreProducto,
            Plan = nombrePlan,
            ValorAnual = TarifaValorAnualFichaHelper.CalcularValorAnualParaFicha(
                producto?.Venta.Tarifa,
                producto?.Venta.Periodo,
                _loggerEventGrid),
            TipoEstructura = tipoEstructura,
            GiroNegocio = giroNegocio,
            RepresentanteLegal = representanteLegal,
            BienesAsegurados = bienesAsegurados
        };
    }

    /// <summary>
    /// Construye el DTO del bien asegurado (ciudad, dirección, material, representante legal) a partir del inmueble de la venta.
    /// </summary>
    /// <param name="venta">Venta de la que se obtiene el inmueble.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Datos del bien asegurado o null si no hay inmueble.</returns>
    private async Task<BienAseguradoDto?> ConstruirBienAseguradoAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        var inmueble = await _inmuebleRepositorio.ObtenerPorIdVentasAsync(venta.IdVentas, cancellationToken);
        if (inmueble == null)
        {
            return null;
        }

        string? ciudad = null;
        if (!string.IsNullOrWhiteSpace(inmueble.IdCatCiudad))
        {
            var catCiudades = await _servicioCatalogos.ObtenerCatalogoCompletoAsync("ciudades", cancellationToken);
            ciudad = InfoClienteCatalogosHelper.ResolverDescripcionDesdeCatalogo(catCiudades, inmueble.IdCatCiudad);
        }

        var direccion = DatosBienesAffinityHelper.ConstruirDireccionDesdeInmuebleParaFicha(inmueble);

        var intervinienteTitular = await ObtenerIntervinienteTitularAsync(venta, cancellationToken);
        var representanteLegal = await ResolverRepresentanteLegalParaVentaAsync(
            venta,
            intervinienteTitular,
            cancellationToken);

        return new BienAseguradoDto
        {
            Ciudad = ciudad,
            Direccion = direccion,
            Material = DetalleEstructuraHelper.FormatearComoTextoLegibleParaFicha(inmueble.DetalleEstructura, _loggerEventGrid),
            RepresentanteLegal = representanteLegal
        };
    }

    /// <summary>
    /// Obtiene el interviniente titular asociado a la venta (cliente titular → interviniente).
    /// </summary>
    /// <param name="venta">Venta con el identificador del cliente titular.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Interviniente titular o null si no existe.</returns>
    private async Task<Interviniente?> ObtenerIntervinienteTitularAsync(Venta venta, CancellationToken cancellationToken)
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

        return await _intervinienteRepositorio.ObtenerPorIdAsync(cliente.IdIntervinientes, cancellationToken);
    }

    /// <summary>
    /// Resuelve el representante legal: primero contacto tipo REPRESENTANTE_LEGAL del cliente contratante
    /// (<c>Clientes.Contactos</c>); si no hay, usa el interviniente de respaldo (contratante o titular según el llamador).
    /// </summary>
    private async Task<string?> ResolverRepresentanteLegalParaVentaAsync(
        Venta venta,
        Interviniente? intervinienteFallback,
        CancellationToken cancellationToken)
    {
        var desdeContacto = await ResolverRepresentanteLegalDesdeContactosContratanteAsync(venta, cancellationToken);
        if (!string.IsNullOrWhiteSpace(desdeContacto))
        {
            return desdeContacto.Trim();
        }

        return intervinienteFallback != null ? ConstruirRepresentanteLegal(intervinienteFallback) : null;
    }

    /// <summary>
    /// Busca en los contactos del contratante el detalle cuyo tipo coincide con REPRESENTANTE_LEGAL en catálogo
    /// o contiene el texto "REPRESENTANTE" en <c>IdCatTipoContacto</c>.
    /// </summary>
    private async Task<string?> ResolverRepresentanteLegalDesdeContactosContratanteAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        if (venta.IdClienteTipoContratante == Guid.Empty)
        {
            return null;
        }

        var idTipoRepresentanteCatalogo = await _servicioCatalogos.ObtenerIdCatalogoDetallePorCodigoVariableAsync(
            CodigoCatalogoTipoContacto,
            CodigoVariableTipoContactoRepresentanteLegal,
            cancellationToken);

        var contactos = await _contactoRepositorio.ConsultarTodosAsync(
            venta.IdClienteTipoContratante,
            new ConsultarContactosFiltros(),
            cancellationToken);

        var representante = contactos.FirstOrDefault(c =>
            c.Activo && EsContactoTipoRepresentanteLegal(c.IdCatTipoContacto, idTipoRepresentanteCatalogo));
        if (representante == null)
        {
            return null;
        }

        var nombre = ContactoHelper.ConstruirNombreCompletoDesdeContacto(representante);
        var identificacion = representante.Identificacion?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(nombre))
        {
            return string.IsNullOrWhiteSpace(identificacion) ? null : identificacion;
        }

        return string.IsNullOrWhiteSpace(identificacion) ? nombre : $"{identificacion} - {nombre}";
    }

    private static bool EsContactoTipoRepresentanteLegal(string? idCatTipoContactoAlmacenado, string? idDetalleCatalogoRepresentante)
    {
        if (string.IsNullOrWhiteSpace(idCatTipoContactoAlmacenado))
        {
            return false;
        }

        var almacenado = idCatTipoContactoAlmacenado.Trim();
        if (!string.IsNullOrWhiteSpace(idDetalleCatalogoRepresentante) &&
            string.Equals(almacenado, idDetalleCatalogoRepresentante.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return almacenado.Contains(FragmentoTextoTipoContactoRepresentante, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Construye la cadena de representante legal: identificación y nombre (o razón social) del interviniente.
    /// </summary>
    /// <param name="interviniente">Interviniente del que se obtienen datos.</param>
    /// <returns>Texto con identificación y nombre o razón social.</returns>
    private static string ConstruirRepresentanteLegal(Interviniente interviniente)
    {
        var identificacion = interviniente.NumeroIdentificacion ?? string.Empty;
        // Cuando es empresa (RazonSocial con valor), usar razón social; si no, nombres y apellidos
        string nombres;
        if (!string.IsNullOrWhiteSpace(interviniente.RazonSocial))
        {
            nombres = interviniente.RazonSocial.Trim();
        }
        else if (!string.IsNullOrWhiteSpace(interviniente.Nombres) || !string.IsNullOrWhiteSpace(interviniente.Apellidos))
        {
            nombres = $"{interviniente.Nombres} {interviniente.Apellidos}".Trim();
        }
        else
        {
            nombres = string.Empty;
        }

        return string.IsNullOrWhiteSpace(nombres) ? identificacion : $"{identificacion} {nombres}";
    }

    /// <summary>
    /// Obtiene los nombres de producto y plan desde el catálogo por IdPlan de la venta (para ProductoEspecificacionesDto).
    /// </summary>
    private async Task<(string Producto, string Plan)> ObtenerNombresProductoYPlanAsync(Venta venta, CancellationToken cancellationToken)
    {
        if (venta.IdPlan <= 0)
        {
            return (string.Empty, string.Empty);
        }

        var planes = await _servicioCatalogos.ObtenerPlanesCompletosAsync(DefaultSponsorIdParaCatalogos, cancellationToken);
        if (planes != null && planes.TryGetValue(venta.IdPlan, out var info))
        {
            return (info.ProductoNombre ?? string.Empty, info.PlanNombre ?? string.Empty);
        }

        return (string.Empty, string.Empty);
    }
}
