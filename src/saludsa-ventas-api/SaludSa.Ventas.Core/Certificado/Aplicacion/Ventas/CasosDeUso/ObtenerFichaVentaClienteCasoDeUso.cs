using System.Globalization;
using System.Text.Json;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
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

    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IDocumentoRepositorio _documentoRepositorio;
    private readonly IObtencionMetodosPagoServicio _obtencionMetodosPagoServicio;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="ObtenerFichaVentaClienteCasoDeUso"/>.
    /// </summary>
    public ObtenerFichaVentaClienteCasoDeUso(
        IVentaRepositorio ventaRepositorio,
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        IDocumentoRepositorio documentoRepositorio,
        IObtencionMetodosPagoServicio obtencionMetodosPagoServicio,
        ILoggerPort logger)
    {
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _documentoRepositorio = documentoRepositorio ?? throw new ArgumentNullException(nameof(documentoRepositorio));
        _obtencionMetodosPagoServicio = obtencionMetodosPagoServicio ?? throw new ArgumentNullException(nameof(obtencionMetodosPagoServicio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<(InformacionProductoDto? Producto, InformacionContratanteDto? Contratante, DatosFacturacionDto? Facturacion)> EjecutarAsync(
        Guid idCliente,
        Guid? idVenta,
        CancellationToken cancellationToken = default)
    {
        var venta = await ResolverVentaAsync(idCliente, idVenta, cancellationToken);
        if (venta == null)
        {
            return (null, null, null);
        }

        var producto = await ConstruirInformacionProductoAsync(venta, cancellationToken);
        var contratante = await ConstruirInformacionContratanteAsync(venta, cancellationToken);
        var facturacion = await ConstruirDatosFacturacionAsync(venta, cancellationToken);

        return (producto, contratante, facturacion);
    }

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

        var filtros = new ConsultarVentasFiltros(IdCliente: idCliente, IdCatEstado: "COMPLETADO", SoloVentasActivas: false);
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

        return new InformacionProductoDto
        {
            IdVenta = venta.IdVentas,
            Poliza = GenerarIdPoliza(venta.IdVentas),
            Estado = venta.Activo ? EstadoActivo : EstadoInactivo,
            Certificado = doc?.NumeroCertificado ?? string.Empty,
            FechaCreacion = FormatearFecha(fechaCreacion),
            FechaVenta = FormatearFecha(fechaVenta),
            FechaVence = fechaVence.HasValue ? FormatearFecha(fechaVence.Value) : string.Empty,
            Periodo = string.IsNullOrWhiteSpace(venta.IdCatPeriodo) ? string.Empty : venta.IdCatPeriodo,
            GraciaDias = venta.CoberturaMesGracia.HasValue ? $"{venta.CoberturaMesGracia} días" : string.Empty,
            Tarifa = venta.Monto.ToString("F2", CultureInfo.InvariantCulture),
            Moneda = MonedaDefault,
            SinDocumentacion = documentos.Count == 0
        };
    }

    private async Task<InformacionContratanteDto?> ConstruirInformacionContratanteAsync(Venta venta, CancellationToken cancellationToken)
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

        string? tipoCuenta = null;
        string? numeroCuenta = null;
        var metodosPago = await _obtencionMetodosPagoServicio.ObtenerMetodosPagoAsync(venta, cancellationToken);
        var primerMetodo = metodosPago.FirstOrDefault();
        if (primerMetodo != null)
        {
            var extraccion = await _obtencionMetodosPagoServicio.ExtraerDatosMetodoPagoAsync(primerMetodo, cancellationToken);
            tipoCuenta = extraccion.tipoCuenta;
            numeroCuenta = extraccion.numeroCuenta;
        }

        var (nombreBanco, tipoCuentaDesc) = ExtraerBancoYTipoCuenta(primerMetodo);
        var numeroEnmascarado = EnmascararNumeroCuenta(numeroCuenta);

        return new InformacionContratanteDto
        {
            Identificacion = interviniente.NumeroIdentificacion ?? string.Empty,
            NumeroCuentaEnmascarado = numeroEnmascarado,
            NombresApellidos = ConstruirNombresCompletos(interviniente),
            Banco = nombreBanco ?? string.Empty,
            Direccion = interviniente.Direccion ?? string.Empty,
            TipoCuenta = tipoCuentaDesc ?? tipoCuenta ?? string.Empty
        };
    }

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

        var telefono = !string.IsNullOrWhiteSpace(interviniente.Telefono)
            ? interviniente.Telefono
            : interviniente.Celular ?? string.Empty;

        return new DatosFacturacionDto
        {
            Identificacion = interviniente.NumeroIdentificacion ?? string.Empty,
            Telefono = telefono,
            NombresApellidos = ConstruirNombresCompletos(interviniente),
            Email = interviniente.CorreoElectronico ?? string.Empty,
            Direccion = interviniente.Direccion ?? string.Empty
        };
    }

    private static string GenerarIdPoliza(Guid idVenta)
    {
        var año = DateTime.UtcNow.Year;
        var guidString = idVenta.ToString("N", CultureInfo.InvariantCulture).Substring(0, 6).ToUpperInvariant();
        return $"POL-{año}-{guidString}";
    }

    private static string FormatearFecha(DateTime? fecha)
    {
        if (!fecha.HasValue || fecha.Value == default)
        {
            return string.Empty;
        }

        return fecha.Value.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);
    }

    private static string ConstruirNombresCompletos(Interviniente i)
    {
        if (!string.IsNullOrWhiteSpace(i.Nombres) || !string.IsNullOrWhiteSpace(i.Apellidos))
        {
            return $"{i.Nombres} {i.Apellidos}".Trim();
        }

        return i.RazonSocial ?? string.Empty;
    }

    private static (string? NombreBanco, string? TipoCuenta) ExtraerBancoYTipoCuenta(MetodoPagoCliente? metodoPago)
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
        catch
        {
            return (null, null);
        }
    }

    private static string EnmascararNumeroCuenta(string? numeroCuenta)
    {
        if (string.IsNullOrWhiteSpace(numeroCuenta))
        {
            return "XXXX XXXX XXXX";
        }

        var limpio = new string(numeroCuenta.Where(char.IsDigit).ToArray());
        if (limpio.Length < 4)
        {
            return "XXXX XXXX XXXX";
        }

        var ultimos4 = limpio.Substring(limpio.Length - 4);
        return $"XXXX XXXX XX{ultimos4}";
    }
}
